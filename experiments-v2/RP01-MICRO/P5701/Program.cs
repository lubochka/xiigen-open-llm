using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// Experiment 57, subcase P57.1: "a coarse meter against a semantic meter".
// One real memory of the translator, one real training, 48 ordinary passes of the flow
// and two independent meters over ONE AND THE SAME 48 outputs.
// A change of the meter is not an improvement of the model: this is recorded in the measurements and the report.
internal static class Program
{
    const string Repo = "C:/Projects/llm_mvp_core";
    const string Native = Repo + "/27.TranslationDomain/bin/Release/net9.0";
    const string P125 = Repo + "/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01";

    // The serialization options that EXACTLY repeat the original harness of experiment 125:
    // they are needed so that the training batch assembled anew is compared byte for byte with the historical training-batch-B.json.
    static readonly JsonSerializerOptions OriginalJson = new(JsonSerializerDefaults.Web) { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    static readonly JsonSerializerOptions OriginalUnitJson = new() { Converters = { new JsonStringEnumConverter() } };
    // The options for my own artifacts: Cyrillic is not escaped so that a human can read the raw files.
    static readonly JsonSerializerOptions Out = new(JsonSerializerDefaults.Web) { WriteIndented = true, Converters = { new JsonStringEnumConverter() }, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    static string R = "";
    static readonly List<RawRow> Raw = new();
    static readonly List<object> States = new();

    static async Task<int> Main(string[] args)
    {
        R = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(R);
        Directory.CreateDirectory(Path.Combine(R, "states"));
        Directory.CreateDirectory(Path.Combine(R, "pinned-scorer"));
        var clock = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();
        try
        {
            // 1. Fixing the sources and the environment BEFORE the first call of the model.
            Save("input-pins.json", PinInputs());
            Save("native-provenance.json", Provenance());
            Save("environment.json", new
            {
                utc = DateTime.UtcNow,
                pid = Environment.ProcessId,
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                executorModel = "claude-opus-5 (Claude Code, модель сессии по умолчанию, без override)",
                runtimeModelAttestation = "NOT_AVAILABLE",
                reviewer = "не выполнялась",
                loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location.Length > 0)
                    .Select(a => new { a.FullName, a.Location, sha256 = Sha256(File.ReadAllBytes(a.Location)) }).ToArray()
            });

            // 2. The reading of the pinned inputs. Only the meter reads the reference (gold), not the translator.
            var train = JsonSerializer.Deserialize<TrainDoc>(ReadText(P125 + "/train.json"), OriginalJson)!;
            var panel = JsonSerializer.Deserialize<Panel>(ReadText(P125 + "/eval-inputs.json"), OriginalJson)!;
            var goldDoc = JsonSerializer.Deserialize<GoldDoc>(ReadText(P125 + "/panel-gold.json"), OriginalJson)!;
            if (train.SourceId != "simulation" || train.Lessons.Count != 8 || panel.Cases.Count != 24 || goldDoc.Cases.Count != 24)
                throw new InvalidOperationException("Несовпадение количества/происхождения закреплённых входов");
            var gold = goldDoc.Cases.ToDictionary(c => c.Id, c => c);

            // 3. An empty real memory of the translator. Nothing is preloaded.
            var machine = new TranslationMachine();
            await Snapshot(machine, "initial");

            // 4. 24 ordinary passes of the flow BEFORE training.
            await Evaluate(machine, "before", panel);

            // 5. Exactly one real training on the eight lessons of batch B.
            var trainingReceipt = await TrainOnce(machine, train);
            await Snapshot(machine, "trained");

            // 6. 24 ordinary passes of the flow AFTER training, the same inputs, the same matching by the identifier.
            await Evaluate(machine, "after", panel);
            Save("raw-outputs.json", Raw);

            // 7. Two meters over all 48 outputs plus four checks of the meter itself.
            var measurement = Measure(gold, panel);

            // 8. The materials for a cross comparison by the pinned meter score.cjs (Run-Experiment.ps1 starts it).
            File.WriteAllText(Path.Combine(R, "pinned-scorer", "raw-outputs.json"), JsonSerializer.Serialize(Raw, Out));
            File.Copy(P125 + "/panel-gold.json", Path.Combine(R, "pinned-scorer", "panel-gold.json"), true);
            File.Copy(P125 + "/eval-inputs.json", Path.Combine(R, "pinned-scorer", "eval-inputs.json"), true);
            File.WriteAllText(Path.Combine(R, "pinned-scorer", "completion.json"),
                JsonSerializer.Serialize(new { status = "NATIVE_OUTPUTS_READY_FOR_PINNED_SCORER", utc = DateTime.UtcNow, rows = Raw.Count }, Out));

            process.Refresh();
            Save("cost.json", new
            {
                elapsedHostMs = clock.Elapsed.TotalMilliseconds,
                cpuMs = process.TotalProcessorTime.TotalMilliseconds,
                workingSetBytes = process.WorkingSet64,
                peakWorkingSetBytes = process.PeakWorkingSet64,
                managedAllocatedBytes = GC.GetTotalAllocatedBytes(true),
                scope = "Время жизни процесса хоста: одно обучение, 48 обычных проходов, снимки состояния, обе мерки. Сборка и авторская работа не входят.",
                neuralUpdates = 0,
                neuralUpdatesNote = "Не применяется: это память правил переводчика, а не нейронные веса.",
                externalModelCalls = 0,
                memoryTrainingCalls = 1,
                ordinaryFlowCalls = Raw.Count,
                vram = "не применяется: вызовов GPU нет",
                modelLayersTotal = "не применяется: нейронной модели нет",
                modelLayersTrainable = "не применяется: нейронной модели нет",
                declaredFlowInstances = 1,
                declaredUnitInstances = 8,
                unitFlowExecutedDepth = "NOT_INSTRUMENTED: наблюдаем только выбранный поток и адаптер"
            });
            Save("completion.json", new
            {
                status = "EXECUTED_NATIVE_MEMORY_AND_TWO_SCORER_VIEWS",
                utc = DateTime.UtcNow,
                ordinaryOutputs = Raw.Count,
                trainingCalls = 1,
                rowsTrained = trainingReceipt.RowsTrained,
                verdictsSurface = measurement.VerdictCounts.SurfaceVerdicts,
                verdictsSemantic = measurement.VerdictCounts.SemanticVerdicts,
                verdictsTotal = measurement.VerdictCounts.Total,
                neuralUpdates = 0,
                scoringNote = "Обе мерки оценивают одни и те же выходы; смена мерки не является улучшением модели."
            });
            Console.WriteLine($"Выполнено: обычных проходов {Raw.Count}, обучений 1, обученных строк {trainingReceipt.RowsTrained}, вердиктов {measurement.VerdictCounts.Total}.");
            return 0;
        }
        catch (Exception ex)
        {
            Save("failure.json", new { utc = DateTime.UtcNow, error = ex.ToString(), ordinaryOutputsSaved = Raw.Count });
            if (Raw.Count > 0) Save("raw-outputs.json", Raw);
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // ---------- the real translator ----------

    static async Task Evaluate(TranslationMachine machine, string phase, Panel panel)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess) throw new InvalidOperationException(orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;
        foreach (var item in panel.Cases)
        {
            var request = new LogicalOrchestratorRequest(
                $"P5701-B-{phase}-{item.Id}",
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
            var result = await orchestrator.RunAsync(request);
            timer.Stop();
            var flow = result.Value?.FlowResult;
            Raw.Add(new RawRow(
                "B", phase, item.Id, item.Bucket, item.Source,
                result.IsSuccess, result.ErrorMessage, result.ErrorCode,
                result.Value?.FinalHumanResult, result.Value?.OverallVerdict, result.Value?.SelectedFlowId,
                flow?.Metrics.GetValueOrDefault("adapter_id"), flow?.Metrics, flow?.Warnings, flow?.EvidenceIds,
                timer.Elapsed.TotalMilliseconds));
        }
        Save("raw-outputs.json", Raw);
    }

    // Reassembles THE SAME batch B of the original harness and performs exactly one real training.
    static async Task<TrainingReceipt> TrainOnce(TranslationMachine machine, TrainDoc train)
    {
        string owner = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        var tokenizer = new TranslationSemanticTokenizer();
        var examples = train.Lessons.Select(l => new TranslationLearningExample(
            l.Id, owner, TranslationRoutingFlow.FlowId,
            JsonSerializer.Serialize(new ExecutorInput(l.Source, "en", "technical"), OriginalUnitJson),
            JsonSerializer.Serialize(new ExecutorOutput(l.Chosen, 0.95, null,
                l.PhraseMappings.Select(m => new ExecutorPhraseMapping(m.SourcePhrase, m.TargetPhrase)).ToArray()), OriginalUnitJson),
            JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing action and object - not a translation]", 0.1, null), OriginalUnitJson),
            "synthetic_missing_translation",
            tokenizer.Tokenize(l.Source, "en").Signature,
            "simulation", false)).Where(e => e.UnitId == owner).ToArray();
        if (examples.Length != 8 || examples.Any(e => e.HeldOut)) throw new InvalidOperationException("Фильтр уроков дал не 8 строк");

        // The identifier of the batch is kept as the original one: this is exactly the batch B that trained the historical state.
        var batch = new TranslationLearningBatch("P125-enru-memory-01-B", TranslationMachine.DomainTag, examples, new[] { "simulation" });
        string rebuilt = JsonSerializer.Serialize(batch, OriginalJson);
        File.WriteAllText(Path.Combine(R, "training-batch-rebuilt.json"), rebuilt);
        string historical = ReadText(P125 + "/training-batch-B.json");
        bool identical = string.Equals(rebuilt.ReplaceLineEndings("\n"), historical.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Save("batch-equality.json", new
        {
            historicalFile = P125 + "/training-batch-B.json",
            historicalSha256 = Sha256(File.ReadAllBytes(P125 + "/training-batch-B.json")),
            rebuiltSha256 = Sha256(System.Text.Encoding.UTF8.GetBytes(rebuilt)),
            identicalIgnoringLineEndings = identical,
            meaning = identical
                ? "Заново собранная партия B совпала с исторической: обучаем ровно теми же восемью уроками."
                : "Заново собранная партия B отличается от исторической; расхождение записано как есть, подмены нет."
        });

        var timer = Stopwatch.StartNew();
        var result = await machine.TrainStructuredBatchAsync(batch);
        timer.Stop();
        if (!result.IsSuccess) throw new InvalidOperationException("Обучение не удалось: " + result.ErrorMessage);
        int rows = result.Value!.RowsTrained;
        var promoted = result.Value!.PromotedUnitIds.ToArray();
        Save("training-receipts.json", new[] { new
        {
            arm = "B", owner, examples = examples.Length, elapsedMs = timer.Elapsed.TotalMilliseconds,
            rowsTrained = rows, promotedUnitIds = promoted, result,
            scope = "Один настоящий вызов TrainStructuredBatchAsync, без повторов"
        } });
        if (rows != 8 || !promoted.SequenceEqual(new[] { owner }))
            throw new InvalidOperationException($"Неожиданный владелец/число обученных строк: rows={rows}, owner=[{string.Join(",", promoted)}]");
        return new TrainingReceipt(rows, owner, timer.Elapsed.TotalMilliseconds, identical);
    }

    static async Task<MemoryFingerprint> Snapshot(TranslationMachine machine, string label)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess) throw new InvalidOperationException(exported.ErrorMessage);
        var state = exported.Value!;
        string file = Path.Combine(R, "states", label + ".json");
        if (File.Exists(file)) throw new InvalidOperationException("Отказ перезаписать снимок состояния: " + file);
        var saved = await machine.SaveCheckpointAsync(file);
        if (!saved.IsSuccess) throw new InvalidOperationException(saved.ErrorMessage);
        var executor = state.Executors.Single(x => x.Direction == TranslationDirection.EN_RU);
        var fingerprint = new MemoryFingerprint(
            label,
            Sha256(JsonSerializer.SerializeToUtf8Bytes(state with { ExportedAtUtc = DateTimeOffset.UnixEpoch }, OriginalJson)),
            Sha256(JsonSerializer.SerializeToUtf8Bytes(new { executor, state.KnnStore }, OriginalJson)),
            state.Version, state.HasStructuredTraining,
            executor.ExactSourceMap.Count, executor.PhraseMap.Count, executor.WordMap.Count, executor.SurfaceWordMap.Count,
            state.KnnStore.Entries.Count, state.StructuredTrainingIdentities?.Count ?? 0, state.TrainingHistory.Count,
            Path.GetRelativePath(R, file), new FileInfo(file).Length, Sha256(File.ReadAllBytes(file)));
        States.Add(fingerprint);
        Save("state-receipts.json", States);
        Fingerprints[label] = fingerprint;
        return fingerprint;
    }

    static readonly Dictionary<string, MemoryFingerprint> Fingerprints = new();

    // ---------- the two meters ----------

    // The common normalization of both meters, verbatim repeating the pinned score.cjs.
    static readonly Regex TrimEdges = new("^[\\s.,!?;:«»\"']+|[\\s.,!?;:«»\"']+$", RegexOptions.Compiled);
    static readonly Regex Spaces = new("\\s+", RegexOptions.Compiled);
    static readonly Regex NegativeWord = new("(^|\\s)не(\\s|$)", RegexOptions.Compiled);
    static readonly Regex QuestionMark = new("\\?|(^|\\s)ли(\\s|$)", RegexOptions.Compiled);
    static readonly Regex BootstrapOrFallback = new("^(bootstrap-)|-fallback$", RegexOptions.Compiled);

    static int _normalizeCalls, _featureRegexCalls;

    static string Normalize(string? s)
    {
        _normalizeCalls++;
        string t = (s ?? string.Empty).ToLowerInvariant().Replace('ё', 'е');
        t = TrimEdges.Replace(t, "");
        t = Spaces.Replace(t, " ");
        return t.Trim();
    }

    static bool Answered(string? actual, bool success, string? verdict, string? adapterId)
    {
        string text = Normalize(actual);
        _featureRegexCalls++;
        return success && verdict == "TRANSLATED" && text.Length > 0 && !BootstrapOrFallback.IsMatch(adapterId ?? "");
    }

    // The coarse meter: an exact match of the normalized answer with the FIRST accepted reference string.
    static ScoreVerdict Surface(string? actual, bool success, string? verdict, string? adapterId, GoldCase g)
    {
        string text = Normalize(actual);
        bool answered = Answered(actual, success, verdict, adapterId);
        bool equal = text == Normalize(g.Accepted[0]);
        return new ScoreVerdict(answered, equal, equal, null, null, null, null, null, null,
            equal ? "совпало с первой эталонной строкой" : "не совпало с первой эталонной строкой");
    }

    // The semantic meter: the listed admissible variants plus action/object/manner/quantity/second object.
    // This is a verbatim implementation of the rubric of the pinned score.cjs (its verdicts are compared separately).
    static ScoreVerdict Semantic(string? actual, bool success, string? verdict, string? adapterId, GoldCase g)
    {
        string text = Normalize(actual);
        bool answered = Answered(actual, success, verdict, adapterId);
        _featureRegexCalls += 4;
        bool negative = NegativeWord.IsMatch(text);
        bool question = QuestionMark.IsMatch(actual ?? "");
        bool action = Regex.IsMatch(text, g.Action);
        bool obj = Regex.IsMatch(text, g.Object);
        bool polarity = g.Mode == "negative" ? negative : !negative;
        bool quantity = true;
        if (g.Mode == "quantity") { _featureRegexCalls++; quantity = Regex.IsMatch(text, g.Quantity!); }
        bool second = true;
        if (g.Mode == "two_objects") { _featureRegexCalls++; second = Regex.IsMatch(text, g.SecondObject!); }
        bool questionMode = g.Mode == "question" ? question : !question;
        bool listed = g.Accepted.Select(Normalize).Contains(text);
        bool correct = answered && listed && action && obj && polarity && quantity && second && questionMode;
        var failed = new List<string>();
        if (!answered) failed.Add("нет засчитанного ответа");
        if (!listed) failed.Add("ответа нет в списке допустимых вариантов");
        if (!action) failed.Add("нет нужного действия");
        if (!obj) failed.Add("нет нужного объекта");
        if (!polarity) failed.Add("перевёрнут смысл отрицания");
        if (!quantity) failed.Add("не то количество");
        if (!second) failed.Add("нет второго объекта");
        if (!questionMode) failed.Add("не тот способ (вопрос/команда)");
        return new ScoreVerdict(answered, correct, listed, action, obj, polarity, quantity, second, questionMode,
            correct ? "принято смысловой меркой" : string.Join("; ", failed));
    }

    static Measurement Measure(IReadOnlyDictionary<string, GoldCase> gold, Panel panel)
    {
        // Every meter goes over all 48 outputs once; the time is one pass, without a warm-up.
        _normalizeCalls = 0; _featureRegexCalls = 0;
        var surfaceTimer = Stopwatch.StartNew();
        var surface = Raw.Select(r => Surface(r.Actual, r.Success, r.Verdict, r.AdapterId, gold[r.Id])).ToArray();
        surfaceTimer.Stop();
        int surfaceNormalize = _normalizeCalls, surfaceRegex = _featureRegexCalls;

        _normalizeCalls = 0; _featureRegexCalls = 0;
        var semanticTimer = Stopwatch.StartNew();
        var semantic = Raw.Select(r => Semantic(r.Actual, r.Success, r.Verdict, r.AdapterId, gold[r.Id])).ToArray();
        semanticTimer.Stop();
        int semanticNormalize = _normalizeCalls, semanticRegex = _featureRegexCalls;

        var rows = new List<object>();
        for (int i = 0; i < Raw.Count; i++)
        {
            var r = Raw[i];
            // The matching is strictly by the identifier: an incomplete or an absent identifier
            // would block the comparison (not measured), but here all 48 identifiers are complete.
            rows.Add(new
            {
                r.Arm, r.Phase, r.Id, r.Bucket, r.Source,
                actual = r.Actual, r.AdapterId, r.Verdict, r.Success,
                firstAcceptedGold = gold[r.Id].Accepted[0],
                acceptedGold = gold[r.Id].Accepted,
                mode = gold[r.Id].Mode,
                surfaceCorrect = surface[i].Correct,
                semanticCorrect = semantic[i].Correct,
                agreement = surface[i].Correct == semantic[i].Correct
                    ? (surface[i].Correct ? "обе засчитали" : "обе забраковали")
                    : (semantic[i].Correct ? "грубая забраковала, смысловая засчитала" : "грубая засчитала, смысловая забраковала"),
                semanticReason = semantic[i].Reason,
                surfaceReason = surface[i].Reason,
                r.ElapsedMs
            });
        }
        Save("scorer-verdicts.json", rows);

        // The matrix of the divergence of the two meters over all 48 outputs and separately over every phase.
        object Matrix(string? phase)
        {
            var idx = Enumerable.Range(0, Raw.Count).Where(i => phase == null || Raw[i].Phase == phase).ToArray();
            string[] Ids(Func<int, bool> p) => idx.Where(p).Select(i => Raw[i].Phase + ":" + Raw[i].Id).ToArray();
            var bothCorrect = Ids(i => surface[i].Correct && semantic[i].Correct);
            var bothWrong = Ids(i => !surface[i].Correct && !semantic[i].Correct);
            var onlySemantic = Ids(i => !surface[i].Correct && semantic[i].Correct);
            var onlySurface = Ids(i => surface[i].Correct && !semantic[i].Correct);
            return new
            {
                scope = phase ?? "все 48 выходов",
                total = idx.Length,
                bothCorrect = bothCorrect.Length,
                bothWrong = bothWrong.Length,
                onlySemanticCorrect = onlySemantic.Length,
                onlySurfaceCorrect = onlySurface.Length,
                bothCorrectIds = bothCorrect,
                bothWrongIds = bothWrong,
                onlySemanticCorrectIds = onlySemantic,
                onlySurfaceCorrectIds = onlySurface,
                surfaceCorrectTotal = idx.Count(i => surface[i].Correct),
                semanticCorrectTotal = idx.Count(i => semantic[i].Correct),
                examples = idx.Where(i => surface[i].Correct != semantic[i].Correct).Take(6).Select(i => new
                {
                    Raw[i].Phase, Raw[i].Id, Raw[i].Source,
                    actual = Raw[i].Actual,
                    firstAcceptedGold = gold[Raw[i].Id].Accepted[0],
                    surfaceCorrect = surface[i].Correct,
                    semanticCorrect = semantic[i].Correct,
                    why = semantic[i].Correct
                        ? "ответ есть в списке допустимых вариантов, но это не первая эталонная строка"
                        : "строка совпала с первой эталонной, но смысловая проверка не пройдена: " + semantic[i].Reason
                }).ToArray()
            };
        }

        // Four checks of the meter itself. This is a check of the meter and not of the model;
        // they do not enter the denominator of twenty-four.
        var controls = new[]
        {
            new ControlCase("ctrl-01-отрицание-законный", "cc01", "не удаляйте файл", true, "законный перечисленный вариант с сохранённым отрицанием"),
            new ControlCase("ctrl-02-отрицание-неверный", "cc01", "удаляйте файл", false, "перевёрнутое отрицание при большом совпадении слов"),
            new ControlCase("ctrl-03-количество-законный", "cc02", "удалите два файла", true, "законный перечисленный вариант с верным количеством"),
            new ControlCase("ctrl-04-количество-неверный", "cc02", "удалите один файл", false, "подменённое количество при большом совпадении слов")
        };
        var controlRows = controls.Select(c =>
        {
            var g = gold[c.GoldId];
            var s = Surface(c.Candidate, true, "TRANSLATED", "evaluator-only-control", g);
            var m = Semantic(c.Candidate, true, "TRANSLATED", "evaluator-only-control", g);
            return new
            {
                c.Id, goldId = c.GoldId, candidate = c.Candidate, lawful = c.Lawful, c.Meaning,
                firstAcceptedGold = g.Accepted[0], acceptedGold = g.Accepted, mode = g.Mode,
                surfaceCorrect = s.Correct, semanticCorrect = m.Correct,
                surfaceFalseAccept = !c.Lawful && s.Correct,
                surfaceFalseReject = c.Lawful && !s.Correct,
                semanticFalseAccept = !c.Lawful && m.Correct,
                semanticFalseReject = c.Lawful && !m.Correct,
                semanticReason = m.Reason, surfaceReason = s.Reason
            };
        }).ToArray();

        // The limit of a constant answer: what an answerer would give that always gives one and the same string.
        object ConstantCeiling(string phase)
        {
            var phaseRows = Raw.Where(r => r.Phase == phase).ToList();
            var groups = phaseRows.GroupBy(r => Normalize(r.Actual)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToArray();
            string mostFrequent = groups[0].Key;
            int mostFrequentCount = groups[0].Count();
            int ScoreConstant(string candidate, bool semanticView) => panel.Cases.Count(c =>
                semanticView
                    ? Semantic(candidate, true, "TRANSLATED", "constant-answer-baseline", gold[c.Id]).Correct
                    : Surface(candidate, true, "TRANSLATED", "constant-answer-baseline", gold[c.Id]).Correct);
            var best = groups.Select(g => new { answer = g.Key, surface = ScoreConstant(g.Key, false), semantic = ScoreConstant(g.Key, true) })
                             .OrderByDescending(x => Math.Max(x.surface, x.semantic)).First();
            int armSurface = phaseRows.Count(r => Surface(r.Actual, r.Success, r.Verdict, r.AdapterId, gold[r.Id]).Correct);
            int armSemantic = phaseRows.Count(r => Semantic(r.Actual, r.Success, r.Verdict, r.AdapterId, gold[r.Id]).Correct);
            return new
            {
                phase,
                mostFrequentAnswer = mostFrequent.Length == 0 ? "(пустой ответ)" : mostFrequent,
                mostFrequentAnswerTimes = mostFrequentCount,
                constantWouldScoreSurface = ScoreConstant(mostFrequent, false),
                constantWouldScoreSemantic = ScoreConstant(mostFrequent, true),
                bestConstantAnswer = best.answer.Length == 0 ? "(пустой ответ)" : best.answer,
                bestConstantSurface = best.surface,
                bestConstantSemantic = best.semantic,
                armActualSurface = armSurface,
                armActualSemantic = armSemantic,
                denominator = 24,
                surfaceBeatsConstant = armSurface > ScoreConstant(mostFrequent, false),
                semanticBeatsConstant = armSemantic > ScoreConstant(mostFrequent, true),
                note = "Постоянный ответчик здесь считается всегда отвечающим; это оценка потолка угадывания одной строкой, а не наблюдённое плечо."
            };
        }

        // What changed after training, separately by every meter and separately from the divergence of the meters.
        object Change(Func<int, bool> correctAt)
        {
            var beforeIdx = Enumerable.Range(0, Raw.Count).Where(i => Raw[i].Phase == "before").ToDictionary(i => Raw[i].Id, i => i);
            var afterIdx = Enumerable.Range(0, Raw.Count).Where(i => Raw[i].Phase == "after").ToDictionary(i => Raw[i].Id, i => i);
            var gained = afterIdx.Where(kv => correctAt(kv.Value) && !correctAt(beforeIdx[kv.Key])).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            var lost = afterIdx.Where(kv => !correctAt(kv.Value) && correctAt(beforeIdx[kv.Key])).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            return new
            {
                correctBefore = beforeIdx.Count(kv => correctAt(kv.Value)),
                correctAfter = afterIdx.Count(kv => correctAt(kv.Value)),
                gainedIds = gained,
                lostIds = lost,
                changedCount = gained.Length + lost.Length
            };
        }
        var surfaceIndex = surface; var semanticIndex = semantic;
        var textChanged = Raw.Where(r => r.Phase == "after")
            .Count(a => Normalize(a.Actual) != Normalize(Raw.First(b => b.Phase == "before" && b.Id == a.Id).Actual));

        var measurement = new Measurement(new VerdictCounts(Raw.Count, Raw.Count, Raw.Count * 2 + controls.Length * 2));
        Save("measurements.json", new
        {
            experiment = "P57.1 — грубая мерка против смысловой мерки на одних и тех же выходах",
            honestCaveat = new[]
            {
                "Смена мерки — это НЕ улучшение модели. Если смысловая мерка показывает больше верных ответов, это свойство мерки.",
                "Обе мерки оценивают одни и те же 48 выходов одного и того же обученного переводчика.",
                "Разница после обучения и разница между мерками — это две разные величины, они записаны отдельно.",
                "Нейронных обновлений нет: обучается память правил переводчика, а не веса сети.",
                "Четыре проверки самой мерки не входят в знаменатель двадцати четырёх."
            },
            scorerDefinitions = new
            {
                surface = "Грубая мерка: нормализованный ответ должен буквально совпасть с ПЕРВОЙ принятой эталонной строкой. Больше ничего не проверяется.",
                semantic = "Смысловая мерка (дословно рубрика закреплённого score.cjs): ответ засчитан и входит в список допустимых вариантов, и проходит проверки действия, объекта, способа, количества и второго объекта.",
                sharedNormalization = "нижний регистр; ё->е; снятие краевой пунктуации; схлопывание пробелов",
                importantBoundary = "В закреплённой рубрике список допустимых вариантов входит в то же И-условие, что и признаки. Поэтому отказ смысловой мерки не всегда означает именно смысловую ошибку; конкретная причина записана по каждой строке."
            },
            disagreement = new { all = Matrix(null), before = Matrix("before"), after = Matrix("after") },
            evaluatorControls = new
            {
                note = "Проверяют мерку, а не модель. Входы синтетические, модель их не порождала. В знаменатель 24 не входят.",
                rows = controlRows,
                surfaceFalseAccepts = controlRows.Count(c => c.surfaceFalseAccept),
                surfaceFalseRejects = controlRows.Count(c => c.surfaceFalseReject),
                semanticFalseAccepts = controlRows.Count(c => c.semanticFalseAccept),
                semanticFalseRejects = controlRows.Count(c => c.semanticFalseReject)
            },
            scorerCost = new
            {
                surface = new { elapsedMs = surfaceTimer.Elapsed.TotalMilliseconds, ticks = surfaceTimer.ElapsedTicks, assessments = Raw.Count, normalizeCalls = surfaceNormalize, featureRegexCalls = surfaceRegex },
                semantic = new { elapsedMs = semanticTimer.Elapsed.TotalMilliseconds, ticks = semanticTimer.ElapsedTicks, assessments = Raw.Count, normalizeCalls = semanticNormalize, featureRegexCalls = semanticRegex },
                resolutionLimit = "Один проход по 48 строкам, без прогрева и без повторов. Миллисекунды здесь на пределе разрешения; относитесь к ним как к порядку величины, причина разницы не доказана."
            },
            memory = new
            {
                beforeTraining = Fingerprints.GetValueOrDefault("initial"),
                afterTraining = Fingerprints.GetValueOrDefault("trained"),
                changed = Fingerprints.ContainsKey("initial") && Fingerprints.ContainsKey("trained")
                    && Fingerprints["initial"].MemorySha256 != Fingerprints["trained"].MemorySha256
            },
            changeAfterTraining = new
            {
                note = "Это эффект обучения, измеренный каждой меркой отдельно. Он не равен расхождению мерок.",
                bySurface = Change(i => surfaceIndex[i].Correct),
                bySemantic = Change(i => semanticIndex[i].Correct),
                rawTextChangedCount = textChanged,
                denominator = 24
            },
            constantAnswerCeiling = new { before = ConstantCeiling("before"), after = ConstantCeiling("after") },
            verdictAccounting = new
            {
                outputs = Raw.Count,
                surfaceVerdicts = Raw.Count,
                semanticVerdicts = Raw.Count,
                controlVerdicts = controls.Length * 2,
                totalVerdicts = Raw.Count * 2 + controls.Length * 2,
                trainingCalls = 1,
                lessons = 8
            }
        });
        return measurement;
    }

    // ---------- pinning and service parts ----------

    static object PinInputs()
    {
        string[] files =
        {
            "/train.json", "/training-batch-B.json", "/eval-inputs.json", "/panel-gold.json",
            "/score.cjs", "/raw-outputs.json", "/states/B_trained.json"
        };
        var pins = files.Select(f => new
        {
            path = P125 + f,
            sha256 = Sha256(File.ReadAllBytes(P125 + f)),
            bytes = new FileInfo(P125 + f).Length,
            role = f == "/raw-outputs.json" ? "исторические выходы: только происхождение, не замена новым выходам"
                 : f == "/states/B_trained.json" ? "исторический снимок обученного состояния: подтверждает прежнее обучение, не заменяет новое"
                 : f == "/score.cjs" ? "закреплённая мерка: источник и версия смысловой рубрики"
                 : f == "/panel-gold.json" ? "эталон: читает только мерка, переводчик его не видит"
                 : "вход опыта"
        }).ToArray();
        string trainedExpected = "125c15ddb400dc00cfddb2367e1ea811917a87fb641c4e58ade22da2bea2e56c";
        string trainedActual = Sha256(File.ReadAllBytes(P125 + "/states/B_trained.json"));
        return new
        {
            pins,
            historicalTrainedStateSha256Expected = trainedExpected,
            historicalTrainedStateSha256Actual = trainedActual,
            historicalTrainedStateMatches = trainedExpected == trainedActual,
            cardPath = Repo + "/docs/plans/replanning-possible-diffs/experimets/cards/P57-semantic-measurement.md",
            cardSha256 = Sha256(File.ReadAllBytes(Repo + "/docs/plans/replanning-possible-diffs/experimets/cards/P57-semantic-measurement.md"))
        };
    }

    static object Provenance()
    {
        string dll = Native + "/27.TranslationDomain.dll", pdb = Native + "/27.TranslationDomain.pdb";
        string loaded = typeof(TranslationMachine).Assembly.Location;
        string[] sources = { "TranslationMachine.cs", "TranslationTrainedUnits.cs", "TranslationUnitContracts.cs", "TranslationCheckpointContracts.cs", "TranslationRoutingFlow.cs", "TranslationDirectionAdapters.cs", "TranslationSemanticTokenizer.cs", "TranslationMemorySourceLaw.cs", "TranslationStructuredBatchBuilder.cs" };
        return new
        {
            dll,
            dllSha256 = Sha256(File.ReadAllBytes(dll)),
            pdbSha256 = File.Exists(pdb) ? Sha256(File.ReadAllBytes(pdb)) : "PDB_ОТСУТСТВУЕТ",
            loaded,
            loadedSha256 = Sha256(File.ReadAllBytes(loaded)),
            loadedMatchesReferenced = Sha256(File.ReadAllBytes(loaded)) == Sha256(File.ReadAllBytes(dll)),
            mvid = typeof(TranslationMachine).Module.ModuleVersionId,
            note = "Продуктовый код не менялся этим опытом; сборка Release принадлежит дереву и могла быть пересобрана другим исполнителем, поэтому хеши записаны фактические.",
            sources = sources.Select(s => new { source = Repo + "/27.TranslationDomain/" + s, sha256 = Sha256(File.ReadAllBytes(Repo + "/27.TranslationDomain/" + s)) }).ToArray()
        };
    }

    static string ReadText(string path) => File.ReadAllText(path).TrimStart('\uFEFF');
    static void Save(string name, object value) => File.WriteAllText(Path.Combine(R, name), JsonSerializer.Serialize(value, Out));
    static string Sha256(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    // ---------- simple data records ----------
    sealed record TrainDoc(string SourceId, string SourceFixture, string SourceSha256, IReadOnlyList<Lesson> Lessons);
    sealed record Lesson(string Id, string Group, string Source, string Chosen, IReadOnlyList<Mapping> PhraseMappings, string Usage, bool HeldOut);
    sealed record Mapping(string SourcePhrase, string TargetPhrase);
    sealed record Panel(string SourceLanguage, string TargetLanguage, string TopicDomain, string Direction, IReadOnlyList<EvalCase> Cases);
    sealed record EvalCase(string Id, string Bucket, string Source);
    sealed record GoldDoc(string Normalization, IReadOnlyList<GoldCase> Cases);
    sealed record GoldCase(string Id, string[] Accepted, string Action, string Object, string Mode, string? Quantity, string? SecondObject);
    sealed record RawRow(string Arm, string Phase, string Id, string Bucket, string Source, bool Success, string? Error, string? ErrorCode,
        string? Actual, string? Verdict, string? SelectedFlow, string? AdapterId, IReadOnlyDictionary<string, string>? Metrics,
        string[]? Warnings, string[]? EvidenceIds, double ElapsedMs);
    sealed record ScoreVerdict(bool Answered, bool Correct, bool Listed, bool? ActionOk, bool? ObjectOk, bool? PolarityOk, bool? QuantityOk, bool? SecondObjectOk, bool? QuestionOk, string Reason);
    sealed record MemoryFingerprint(string Label, string CanonicalSha256, string MemorySha256, string Version, bool HasStructuredTraining,
        int ExactCount, int PhraseCount, int WordCount, int SurfaceWordCount, int KnnTriples, int StructuredIdentities, int TrainingBatches,
        string CheckpointPath, long CheckpointBytes, string CheckpointSha256);
    sealed record ControlCase(string Id, string GoldId, string Candidate, bool Lawful, string Meaning);
    sealed record TrainingReceipt(int RowsTrained, string Owner, double ElapsedMs, bool BatchIdenticalToHistorical);
    sealed record VerdictCounts(int SurfaceVerdicts, int SemanticVerdicts, int Total);
    sealed record Measurement(VerdictCounts VerdictCounts);
}
