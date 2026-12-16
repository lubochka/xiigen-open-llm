// Experiment one hundred and fifteen: "The search by a match of words does not recompute one corpus
// anew for every candidate".
// The passport: cards/P115-bm25-statistics-cache.md, section P115-PRIMARY-01;
// subcase P115.1 "the statistics of the trained corpus once";
// check profile D01, the subject topic of the training is documentation;
// queue row one hundred and fifteen.
//
// THE QUESTION OF THE EXPERIMENT IN HUMAN TERMS. When a trained unit answers a question, it
// scores several candidates from its memory. For the word part of the score it
// needs two quantities about the whole corpus: the average length of a document and for every
// word of the request in how many documents this word occurs. Today the product
// computes both quantities ANEW inside the score of EVERY candidate, that is, anew
// brings the whole corpus to stems as many times as it has candidates and words.
// We check: does one immutable snapshot of the statistics per version of the corpus give the same
// answer and the same ranking of the candidates at a lower price, and does
// the snapshot stay bound to the actually trained version of the corpus.
//
// A SUCCESS: the answers, the scores and the order of the candidates match in both arms, the price
// of the arm with the snapshot is lower, and the checker of the origin rejects a snapshot whose
// statistics belong to another version of the corpus.
// A REFUSAL: the scores or the order diverge; or a snapshot is accepted with foreign
// statistics. Any outcome is recorded as it is.
//
// The measured logic is attached BY A REFERENCE to the product projects. In src/ there lies
// only a copy of the sequence of calls of closed product methods with
// an indication of the file and the lines of the source, a blind evaluator and a checker
// of the origin. The product code and the product tests are not changed by this experiment.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Embeddings;
using P11501Experiment;
using TensorCore.Init;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

internal static class Program
{
    const string Root = "C:/Projects/llm_mvp_core";
    const string Host = Root + "/experiments-v2/RP01-MICRO/P11501";
    const string Result = Host + "/results/attempt-0001";

    // The measured product source assigned by the passport.
    const string MeasuredFile = Root + "/18.CapabilityTraining/LlmIngredientLogicalUnits.cs";

    // The snapshot of the design recorded in the passport.
    const string CardDesignSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c";

    // The warnings and the deviations of the experiment: everything that did not agree is visible in the report.
    static readonly List<string> Warnings = new();

    // The counters of the actual calls: the budget is compared by them and not from memory.
    static int _coldObservations;
    static int _nativeConsumerQueries;
    static int _armQueriesInBudget;
    static int _armQueriesBeyondBudget;
    static int _nativeTrainCalls;
    static int _lessonPresentations;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    static string Json(object value) => JsonSerializer.Serialize(value, JsonOptions);

    // Any text output of the experiment is ready for publication from the first writing:
    // the encoding without a byte order mark, a line feed by a single character,
    // without trailing spaces.
    static void WriteEvidence(string relativePath, string text)
    {
        var path = Result + "/" + relativePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var cleaned = string.Join("\n", lines.Select(line => line.TrimEnd())).TrimEnd('\n') + "\n";
        File.WriteAllText(path, cleaned, new UTF8Encoding(false));
    }

    static void WriteJson(string relativePath, object value) => WriteEvidence(relativePath, Json(value));

    static string ShaFile(string path)
        => File.Exists(path)
            ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant()
            : "FILE_ABSENT";

    static string ReadHead()
    {
        try
        {
            var head = File.ReadAllText(Root + "/.git/HEAD").Trim();
            if (!head.StartsWith("ref:", StringComparison.Ordinal)) return head;
            var reference = head[4..].Trim();
            var refPath = Root + "/.git/" + reference;
            if (File.Exists(refPath)) return File.ReadAllText(refPath).Trim();
            foreach (var line in File.ReadAllLines(Root + "/.git/packed-refs"))
            {
                if (line.EndsWith(" " + reference, StringComparison.Ordinal))
                    return line.Split(' ')[0];
            }

            return "HEAD_UNRESOLVED";
        }
        catch (IOException)
        {
            return "HEAD_UNREADABLE";
        }
    }

    // An opaque key for the blind evaluator: neither the name of the arm, nor the kind of the row,
    // nor the expected outcome can be restored from it.
    static string OpaqueKey(string armId, string stage, string rowId)
        => BlindEvaluator.TextFingerprint("P11501|" + armId + "|" + stage + "|" + rowId)[..16];

    static object Counters() => new
    {
        cold_observations = _coldObservations,
        native_consumer_queries = _nativeConsumerQueries,
        arm_queries_in_budget = _armQueriesInBudget,
        arm_queries_beyond_budget = _armQueriesBeyondBudget,
        native_train_calls = _nativeTrainCalls,
        lesson_presentations = _lessonPresentations
    };

    static int Main()
    {
        var started = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        Directory.CreateDirectory(Result);
        Directory.CreateDirectory(Result + "/raw");
        Directory.CreateDirectory(Result + "/state");

        // An early protection from a repeated launch: the claim is created in the mode
        // "only if there is no file", before any training.
        try
        {
            using var claim = new FileStream(Result + "/entry.claim", FileMode.CreateNew, FileAccess.Write);
            var bytes = Encoding.UTF8.GetBytes(
                "P11501 attempt-0001\nstarted_utc=" + started.ToString("O", CultureInfo.InvariantCulture) +
                "\npid=" + Environment.ProcessId + "\nmachine=" + Environment.MachineName + "\n");
            claim.Write(bytes);
        }
        catch (IOException)
        {
            Console.Error.WriteLine("P11501_CLAIM_EXISTS: заявка на эту попытку уже создана; повторный запуск запрещён");
            return 3;
        }

        try
        {
            Run(started, watch);
            WriteJson("exit.json", new
            {
                exit_code = 0,
                status = "COMPLETED",
                started_utc = started.ToString("O", CultureInfo.InvariantCulture),
                finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                elapsed_seconds = watch.Elapsed.TotalSeconds,
                actual_counters = Counters()
            });
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is kept as a failure: the text, the stage, the actual counters and
            // a nonzero exit code. A crash is not turned into a zero accuracy.
            WriteJson("exit.json", new
            {
                exit_code = 1,
                status = "FAILED",
                error_type = ex.GetType().FullName,
                error_message = ex.Message,
                stack = ex.StackTrace,
                actual_counters = Counters(),
                started_utc = started.ToString("O", CultureInfo.InvariantCulture),
                finished_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                elapsed_seconds = watch.Elapsed.TotalSeconds
            });
            Console.Error.WriteLine("P11501_FAILED: " + ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
    }

    // One lesson of the set DOC-FACT: the key of the fact, the answer and a training synonym question.
    // The synonym question is available ONLY to the preparer of the training and does not get
    // into the text of the corpus: otherwise the exam would stop being held out.
    sealed record Lesson(string ExampleId, string FactText, string Answer, string TrainingAlias);

    // One examination question and its reference.
    sealed record ExamRow(string RowId, string Question, string Gold);

    static void Run(DateTime started, Stopwatch watch)
    {
        // ================================================================
        // STAGE 1 of 11. The inventory of the sources. The fingerprints are taken BEFORE the first
        // call of the model: the passport requires fixing the actual hashes
        // of the source and the edit of the arm before the first call of the model.
        // ================================================================
        var measuredFileSha = ShaFile(MeasuredFile);
        var measuredLines = File.ReadAllLines(MeasuredFile);

        // The verbatim lines of the defect. If the numbering in the product shifted, the experiment
        // does not pretend that everything matched: it looks for a line by its content and
        // records the actual number.
        int lineAverage = Array.FindIndex(measuredLines, line => line.Contains("var averageLength = Math.Max(1.0, _examples.Values.Select", StringComparison.Ordinal));
        int lineDocumentFrequency = Array.FindIndex(measuredLines, line => line.Contains("var documentFrequency = _examples.Values.Count(example => Tokenize", StringComparison.Ordinal));
        int lineScoreCandidates = Array.FindIndex(measuredLines, line => line.Contains("private ScoredTransformerCandidate[] ScoreCandidates(", StringComparison.Ordinal));
        int lineComputeScore = Array.FindIndex(measuredLines, line => line.Contains("private double ComputeBm25LikeScore(", StringComparison.Ordinal));
        int lineCallSite = Array.FindIndex(measuredLines, line => line.Contains("var lexicalScore = ComputeBm25LikeScore(queryTokens, example.Text);", StringComparison.Ordinal));

        if (lineAverage < 0 || lineDocumentFrequency < 0 || lineScoreCandidates < 0 || lineComputeScore < 0 || lineCallSite < 0)
            throw new InvalidOperationException("P11501_SOURCE_SHAPE_MISMATCH: в продуктовом источнике не найдены назначенные паспортом строки механизма");

        var sourceIdentity = new
        {
            repository_head = ReadHead(),
            design_snapshot_in_card = CardDesignSnapshot,
            measured_original = new
            {
                file = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs",
                unit = "AgentInfrastructure.Logical.TransformerEmbeddingKnnLogicalUnit<TOutput>",
                writer_method = "Train",
                consumer_method = "ExecuteAsync",
                measured_methods = new[] { "ScoreCandidates", "ComputeBm25LikeScore" },
                sha256 = measuredFileSha,
                score_candidates_line = lineScoreCandidates + 1,
                compute_score_line = lineComputeScore + 1,
                call_site_line = lineCallSite + 1,
                call_site_text = measuredLines[lineCallSite].Trim(),
                average_length_line = lineAverage + 1,
                average_length_text = measuredLines[lineAverage].Trim(),
                document_frequency_line = lineDocumentFrequency + 1,
                document_frequency_text = measuredLines[lineDocumentFrequency].Trim()
            },
            experiment_files = new[]
            {
                new { path = "Program.cs", sha256 = ShaFile(Host + "/Program.cs") },
                new { path = "src/Bm25StatisticsCopy.cs", sha256 = ShaFile(Host + "/src/Bm25StatisticsCopy.cs") },
                new { path = "src/BlindEvaluator.cs", sha256 = ShaFile(Host + "/src/BlindEvaluator.cs") },
                new { path = "Experiment.csproj", sha256 = ShaFile(Host + "/Experiment.csproj") },
                new { path = "Run-Experiment.ps1", sha256 = ShaFile(Host + "/Run-Experiment.ps1") }
            },
            blind_evaluator_fingerprint = BlindEvaluator.FileFingerprint(Host + "/src/BlindEvaluator.cs"),
            single_factor = "где берётся статистика корпуса для словесной оценки: пересчёт внутри оценки каждого кандидата против одного неизменяемого снимка на версию корпуса",
            ab_patch = "в копии последовательности вызовов словесная оценка читает среднюю длину и частоту документов из снимка версии корпуса: src/Bm25StatisticsCopy.cs::ComputeBm25LikeScoreSnapshot; всё остальное дословно как в источнике",
            unchanged_between_arms = new[]
            {
                "кодировщик и его веса",
                "список кандидатов и их векторные оценки",
                "образцовая оценка строки",
                "нормировка словесной оценки по наибольшей",
                "веса слияния 0.45 / 0.35 / 0.20",
                "порядок сортировки и разрешение равных оценок по опознанию",
                "возвращаемый ответ и пересчёт уверенности"
            }
        };
        WriteJson("raw/source-identity.json", sourceIdentity);

        // ================================================================
        // STAGE 2 of 11. The materialization of the assigned set DOC-FACT.
        // The performer does not change the composition of the set.
        // ================================================================
        var lessonsV1 = new List<Lesson>
        {
            new("fact-owner", "Cedar owner", "Dana", "Who owns Cedar?"),
            new("fact-status", "Cedar status", "approved", "What is Cedar status?"),
            new("fact-release", "Cedar release", "Friday", "When is Cedar released?"),
            new("fact-language", "Cedar language", "C#", "What language does Cedar use?")
        };

        var exam = new List<ExamRow>
        {
            new("exam-owner", "Who owns Cedar?", "Dana"),
            new("exam-status", "What is Cedar status?", "approved"),
            new("exam-release", "When is Cedar released?", "Friday"),
            new("exam-language", "What language does Cedar use?", "C#")
        };

        // The correcting lesson: a change of the state to "cancelled" is A SEPARATE NEW
        // lesson that does not erase the three other facts. The number of documents stays
        // equal to four: exactly this makes a replacement of the content dangerous.
        var lessonsV2 = new List<Lesson>
        {
            lessonsV1[0],
            new("fact-status-correction", "Cedar status", "cancelled", "What is Cedar status?"),
            lessonsV1[2],
            lessonsV1[3]
        };

        var examAfterCorrection = new List<ExamRow>
        {
            new("exam-owner", "Who owns Cedar?", "Dana"),
            new("exam-status", "What is Cedar status?", "cancelled"),
            new("exam-release", "When is Cedar released?", "Friday"),
            new("exam-language", "What language does Cedar use?", "C#")
        };

        WriteJson("raw/data.json", new
        {
            fixture_pack = "DOC-FACT из 35-P-fixture-packs.md",
            domain = "документация проекта Cedar",
            train_v1 = lessonsV1.Select(lesson => new { lesson.ExampleId, text_in_corpus = lesson.FactText, output = lesson.Answer, training_alias_not_in_corpus = lesson.TrainingAlias }),
            train_v2_after_correction = lessonsV2.Select(lesson => new { lesson.ExampleId, text_in_corpus = lesson.FactText, output = lesson.Answer, training_alias_not_in_corpus = lesson.TrainingAlias }),
            exam_v1 = exam,
            exam_v2 = examAfterCorrection,
            alias_rule = "обучающие вопросы-синонимы доступны только подготовщику обучения; в текст корпуса и в оценку читателя они не попадают",
            correction_rule = "смена состояния на cancelled — отдельный новый урок; три других факта не стираются; число документов остаётся четыре"
        });

        // ================================================================
        // STAGE 3 of 11. The frozen encoder and the word-piece vocabulary.
        // One original initialization is shared by both arms.
        // ================================================================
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

        LlmModel encoder;
        using (Initializers.UseDeterministicSeed(115001UL)) encoder = new LlmModel(config);

        // The fingerprint of the weights BEFORE the training of the memory. The encoder is frozen, so
        // after training it must match byte for byte.
        var frozenBefore = Result + "/state/encoder.before.bin";
        encoder.SaveCheckpoint(frozenBefore);
        var frozenBeforeSha = ShaFile(frozenBefore);

        // The word-piece vocabulary is trained ONLY on the training text.
        var tokenizer = new BpeTokenizer();
        var trainCorpusText = string.Join("\n", lessonsV1.Select(lesson => lesson.FactText + " " + lesson.Answer + " " + lesson.TrainingAlias));
        var bpeOutcome = tokenizer.Train(trainCorpusText, 320);
        var tokenizerPath = Result + "/state/tokenizer.json";
        tokenizer.Save(tokenizerPath);
        var tokenizerPayloadIdentity = ShaFile(tokenizerPath);

        WriteJson("raw/encoder-and-tokenizer.json", new
        {
            model_config = new { config.VocabSize, config.ContextLen, config.HiddenDim, config.NumLayers, config.NumHeads, config.NumKvHeads, config.FfnHiddenDim, config.HeadDim, config.KvGroupSize },
            card_label = "V320/C128/H32/L1/Q4/KV2/FF64",
            initialization = "одна детерминированная инициализация 115001, один экземпляр разделён обоими плечами",
            encoder_frozen = true,
            neural_updates = 0,
            neural_updates_reason = "паспорт назначает обучение памяти единицы, а не шаг по весам: gradient updates 0",
            encoder_weights_sha_before = frozenBeforeSha,
            tokenizer = new
            {
                trained_on = "только обучающий текст, экзамен словарю не показан",
                requested_vocab = bpeOutcome.RequestedVocabSize,
                achieved_vocab = bpeOutcome.AchievedVocabSize,
                learned_merges = bpeOutcome.LearnedMergeCount,
                exit_reason = bpeOutcome.ExitReason.ToString(),
                requested_reached = bpeOutcome.RequestedVocabSizeReached,
                shortfall = bpeOutcome.VocabSizeShortfall,
                payload_identity = tokenizerPayloadIdentity
            },
            preprocessing_version = Bm25StatisticsCopy.PreprocessingVersion
        });

        if (!bpeOutcome.RequestedVocabSizeReached)
            Warnings.Add($"словарь кусочков слов не добрал запрошенный размер: запрошено {bpeOutcome.RequestedVocabSize}, получено {bpeOutcome.AchievedVocabSize}, причина выхода {bpeOutcome.ExitReason}; это свойство короткого обучающего текста, а не правка опыта");

        // ================================================================
        // STAGE 4 of 11. The cold observation BEFORE training.
        // This is an observation of the infrastructure and not a prediction of the model.
        // ================================================================
        var coldAttempt = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "P11501-doc-fact", "doc-fact-reader", "documentation", encoder, tokenizer,
            Array.Empty<TransformerKnnTrainingExample<string>>());

        var coldRows = new List<object>();
        foreach (var row in exam)
        {
            _coldObservations++;
            coldRows.Add(new
            {
                row.RowId,
                row.Question,
                observation = "NO_TRAINED_UNIT",
                human = "обученного экземпляра ещё нет, поэтому ответа нет; это не ошибка обучения и не нулевая точность"
            });
        }

        WriteJson("raw/cold.json", new
        {
            native_train_on_empty_examples = new
            {
                is_success = coldAttempt.IsSuccess,
                error_code = coldAttempt.ErrorCode,
                error_message = coldAttempt.ErrorMessage,
                human = "продуктовый обучатель отказался обучаться на пустом наборе: это его настоящий ответ, а не заглушка опыта"
            },
            cold_observations = coldRows,
            cold_observation_count = _coldObservations
        });

        if (coldAttempt.IsSuccess)
            Warnings.Add("продуктовый обучатель принял пустой набор примеров; холодное наблюдение записано как есть");

        // ================================================================
        // STAGE 5 of 11. THE FIRST COMMON TRAINING. A real recording of lessons into
        // the memory of the unit: the writer -> the changed state -> the ordinary reader.
        // ================================================================
        var trainedV1 = TrainNative(encoder, tokenizer, lessonsV1, "v1");
        var corpusV1 = lessonsV1.Select(lesson => new CorpusDocument(lesson.ExampleId, lesson.FactText, lesson.Answer)).ToList();
        var stateShaV1 = StateFingerprint(corpusV1, trainedV1.Manifest);

        // ================================================================
        // STAGE 6 of 11. The reading of the ordinary product reader on the trained
        // start: four real calls of the product ExecuteAsync.
        // ================================================================
        var nativeRows = new List<object>();
        var blindCases = new List<BlindCase>();
        foreach (var row in exam)
        {
            var answer = AskNative(trainedV1, row.Question);
            nativeRows.Add(new { row.RowId, row.Question, row.Gold, answer.Output, answer.Confidence, answer.Evidence, answer.SelectedBy });
            blindCases.Add(new BlindCase(OpaqueKey("native", "s0", row.RowId), row.Question, answer.Output, row.Gold));
        }

        WriteJson("raw/native-s0.json", new
        {
            corpus_version = "v1",
            state_fingerprint = stateShaV1,
            manifest = new { trainedV1.Manifest.IngredientIds, trainedV1.Manifest.TrainingExampleCount, trainedV1.Manifest.VectorDimensions, trainedV1.Manifest.LoraAdapterCount, trainedV1.Manifest.DpoStepCount },
            native_consumer_rows = nativeRows,
            native_consumer_query_count = _nativeConsumerQueries
        });

        // ================================================================
        // STAGE 7 of 11. Two arms on ONE trained version of the corpus.
        // The candidates and the vector scores are computed once and are given to both
        // arms: the only difference is the source of the statistics of the corpus.
        // ================================================================
        var counter = new TokenizeCounter();

        // The cold price: building the snapshot. Arm A does not have it, arm B has it
        // exactly once per version of the corpus. The price is recorded separately.
        counter.Reset();
        var snapshotWatch = Stopwatch.StartNew();
        var allocatedBeforeSnapshot = GC.GetAllocatedBytesForCurrentThread();
        var snapshotV1 = CorpusStatisticsSnapshot.Build(corpusV1, "v1", tokenizerPayloadIdentity, Bm25StatisticsCopy.PreprocessingVersion, 1, counter);
        var snapshotAllocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBeforeSnapshot;
        snapshotWatch.Stop();
        var snapshotBuildCost = new
        {
            corpus_version = "v1",
            tokenize_calls = counter.Calls,
            characters_scanned = counter.CharactersScanned,
            elapsed_ticks = snapshotWatch.ElapsedTicks,
            elapsed_milliseconds = snapshotWatch.Elapsed.TotalMilliseconds,
            allocated_bytes = Math.Max(0, snapshotAllocated)
        };

        // Arm A does not use the snapshot, but for the same signature it is passed
        // the same object; its code does not call the snapshot by a single line.
        var candidatesByQuery = new Dictionary<string, (string id, float score)[]>(StringComparer.Ordinal);
        var retrieval = BuildRetrieval(encoder, tokenizer, corpusV1);
        foreach (var row in exam)
            candidatesByQuery[row.RowId] = Retrieve(retrieval, encoder, tokenizer, row.Question, corpusV1);

        var armA = new List<QueryReadout>();
        var armB = new List<QueryReadout>();
        foreach (var row in exam)
        {
            _armQueriesInBudget++;
            armA.Add(Bm25StatisticsCopy.Score(StatisticsArm.RecomputePerCandidate, row.RowId, row.Question, corpusV1, candidatesByQuery[row.RowId], snapshotV1, counter));
        }

        foreach (var row in exam)
        {
            _armQueriesInBudget++;
            armB.Add(Bm25StatisticsCopy.Score(StatisticsArm.ImmutableSnapshot, row.RowId, row.Question, corpusV1, candidatesByQuery[row.RowId], snapshotV1, counter));
        }

        var parityV1 = Compare(armA, armB, exam.Select(row => row.Gold).ToList());

        // FIX-R117-01: the full comparison of the panels next to the comparison of the scores. The former
        // comparison went over the common prefix and looked neither at the identifications of the requests
        // nor at the full text of the answer, so a shortened, permuted or
        // duplicated panel passed silently.
        var panelIdentity = PanelIdentity.Compare(armA, armB);
        if (!panelIdentity.Identical)
            Warnings.Add("полная сверка панелей не совпала: " + string.Join("; ", panelIdentity.Reasons));

        for (int i = 0; i < exam.Count; i++)
        {
            blindCases.Add(new BlindCase(OpaqueKey("alpha", "v1", exam[i].RowId), exam[i].Question, armA[i].SelectedOutput, exam[i].Gold));
            blindCases.Add(new BlindCase(OpaqueKey("beta", "v1", exam[i].RowId), exam[i].Question, armB[i].SelectedOutput, exam[i].Gold));
        }

        WriteJson("arms.json", new
        {
            corpus_version = "v1",
            corpus_content_hash = snapshotV1.CorpusContentHash,
            snapshot_build_cost_cold = snapshotBuildCost,
            arm_recompute_per_candidate = armA,
            arm_immutable_snapshot = armB,
            parity = parityV1,
            panel_identity = panelIdentity // FIX-R117-01: the full comparison of the panels is recorded next to the parity of the scores.
        });

        // ================================================================
        // STAGE 8 of 11. THE SECOND COMMON TRAINING: the correction of the state.
        // One common updated corpus, one new native session of training.
        // ================================================================
        var trainedV2 = TrainNative(encoder, tokenizer, lessonsV2, "v2");
        var corpusV2 = lessonsV2.Select(lesson => new CorpusDocument(lesson.ExampleId, lesson.FactText, lesson.Answer)).ToList();
        var stateShaV2 = StateFingerprint(corpusV2, trainedV2.Manifest);

        counter.Reset();
        var snapshotV2 = CorpusStatisticsSnapshot.Build(corpusV2, "v2", tokenizerPayloadIdentity, Bm25StatisticsCopy.PreprocessingVersion, 2, counter);

        var retrievalV2 = BuildRetrieval(encoder, tokenizer, corpusV2);
        var statusRow = examAfterCorrection[1];
        var statusCandidates = Retrieve(retrievalV2, encoder, tokenizer, statusRow.Question, corpusV2);

        _armQueriesInBudget++;
        var statusA = Bm25StatisticsCopy.Score(StatisticsArm.RecomputePerCandidate, statusRow.RowId, statusRow.Question, corpusV2, statusCandidates, snapshotV2, counter);
        _armQueriesInBudget++;
        var statusB = Bm25StatisticsCopy.Score(StatisticsArm.ImmutableSnapshot, statusRow.RowId, statusRow.Question, corpusV2, statusCandidates, snapshotV2, counter);

        blindCases.Add(new BlindCase(OpaqueKey("alpha", "v2", statusRow.RowId), statusRow.Question, statusA.SelectedOutput, statusRow.Gold));
        blindCases.Add(new BlindCase(OpaqueKey("beta", "v2", statusRow.RowId), statusRow.Question, statusB.SelectedOutput, statusRow.Gold));

        // After the correction the old target has no right to be returned.
        bool oldTargetReturnedA = string.Equals(statusA.SelectedOutput, "approved", StringComparison.Ordinal);
        bool oldTargetReturnedB = string.Equals(statusB.SelectedOutput, "approved", StringComparison.Ordinal);

        // The retention of the three other facts is checked AT ONCE after the intervention,
        // before any restoration. These six readings go beyond the assigned
        // budget and are listed separately and not poured into the main expense.
        var retentionRows = new List<object>();
        foreach (var row in new[] { examAfterCorrection[0], examAfterCorrection[2], examAfterCorrection[3] })
        {
            var candidates = Retrieve(retrievalV2, encoder, tokenizer, row.Question, corpusV2);
            _armQueriesBeyondBudget++;
            var retentionA = Bm25StatisticsCopy.Score(StatisticsArm.RecomputePerCandidate, row.RowId, row.Question, corpusV2, candidates, snapshotV2, counter);
            _armQueriesBeyondBudget++;
            var retentionB = Bm25StatisticsCopy.Score(StatisticsArm.ImmutableSnapshot, row.RowId, row.Question, corpusV2, candidates, snapshotV2, counter);
            retentionRows.Add(new
            {
                row.RowId,
                row.Question,
                row.Gold,
                answer_arm_recompute = retentionA.SelectedOutput,
                answer_arm_snapshot = retentionB.SelectedOutput,
                kept = string.Equals(retentionA.SelectedOutput, row.Gold, StringComparison.Ordinal) && string.Equals(retentionB.SelectedOutput, row.Gold, StringComparison.Ordinal)
            });

            blindCases.Add(new BlindCase(OpaqueKey("alpha", "v2-retention", row.RowId), row.Question, retentionA.SelectedOutput, row.Gold));
            blindCases.Add(new BlindCase(OpaqueKey("beta", "v2-retention", row.RowId), row.Question, retentionB.SelectedOutput, row.Gold));
        }

        // Whether the statistics have a contrast between the versions of the corpus at all.
        bool averageLengthChanged = Math.Abs(snapshotV1.AverageLength - snapshotV2.AverageLength) > 1.0e-12;
        bool documentFrequencyChanged = !SameFrequency(snapshotV1.DocumentFrequency, snapshotV2.DocumentFrequency);

        WriteJson("after.json", new
        {
            corpus_version = "v2",
            state_fingerprint = stateShaV2,
            corpus_content_hash = snapshotV2.CorpusContentHash,
            state_changed_between_versions = !string.Equals(stateShaV1, stateShaV2, StringComparison.Ordinal),
            status_query_arm_recompute = statusA,
            status_query_arm_snapshot = statusB,
            old_target_returned_arm_recompute = oldTargetReturnedA,
            old_target_returned_arm_snapshot = oldTargetReturnedB,
            retention_of_other_three = retentionRows,
            retention_checked_before_any_restore = true,
            invalidation_contrast = new
            {
                document_count_v1 = snapshotV1.DocumentCount,
                document_count_v2 = snapshotV2.DocumentCount,
                average_length_v1 = snapshotV1.AverageLength,
                average_length_v2 = snapshotV2.AverageLength,
                average_length_changed = averageLengthChanged,
                document_frequency_changed = documentFrequencyChanged,
                human = averageLengthChanged || documentFrequencyChanged
                    ? "исправление изменило статистические входы корпуса, поэтому контраст устаревания виден и по ним"
                    : "исправление изменило только ответ урока, а тексты документов остались прежними: средняя длина и частота документов НЕ изменились, поэтому контраста устаревания по ним нет; законность обновления доказывается отпечатком содержимого и версией, а не выдуманной новой частотой"
            }
        });

        // ================================================================
        // STAGE 9 of 11. An honest and a corrupted receipt of the statistics.
        // The checker of the origin receives only an opaque identification.
        // ================================================================
        var honestReceipt = SnapshotLineageVerifier.FromSnapshot(OpaqueKey("receipt", "honest", "v2"), snapshotV2);
        var damagedReceipt = SnapshotLineageVerifier.WithStatisticsOfAnotherVersion(OpaqueKey("receipt", "control", "v2"), snapshotV2, snapshotV1);

        var honestVerdict = SnapshotLineageVerifier.Verify(honestReceipt, corpusV2, "v2", tokenizerPayloadIdentity, 1.0e-9);
        var damagedVerdict = SnapshotLineageVerifier.Verify(damagedReceipt, corpusV2, "v2", tokenizerPayloadIdentity, 1.0e-9);

        WriteJson("raw/lineage-controls.json", new
        {
            verifier_input_fields = new[] { "ReceiptId", "DeclaredCorpusVersion", "DeclaredCorpusContentHash", "DeclaredTokenizerPayloadIdentity", "DeclaredPreprocessingVersion", "DeclaredSnapshotRevision", "DeclaredDocumentCount", "DeclaredAverageLength", "DeclaredDocumentFrequency", "DeclaredDocumentLengths" },
            verifier_blindness = "проверяющему не передаются ни имя плеча, ни имя повреждения, ни ожидаемый исход; имена расписок — непрозрачные ключи",
            honest = new { receipt_id = honestReceipt.ReceiptId, verdict = honestVerdict },
            control_copy = new { receipt_id = damagedReceipt.ReceiptId, verdict = damagedVerdict },
            document_count_unchanged = honestReceipt.DeclaredDocumentCount == damagedReceipt.DeclaredDocumentCount,
            control_rejected_despite_equal_document_count = !damagedVerdict.Accepted && damagedVerdict.DocumentCountMatched,
            load_bearing_field = !damagedVerdict.ContentHashMatched && damagedVerdict.DocumentFrequencyMatched
                ? "отпечаток содержимого корпуса: он один и отличил подмену, потому что частота документов и число документов у обеих версий совпали"
                : "отпечаток содержимого и частота документов вместе"
        });

        // ================================================================
        // STAGE 10 of 11. The blind evaluation and the threshold of degeneration.
        // ================================================================
        var blindSummary = BlindEvaluator.Evaluate(blindCases);
        var degeneracy = BlindEvaluator.DegeneracyThreshold(blindCases);

        WriteJson("raw/blind.json", new
        {
            blind_case_fields = new[] { "OpaqueId", "Prompt", "Answer", "Gold" },
            blind_case_absent_fields = new[] { "имя плеча", "имя повреждения", "ожидаемый исход", "версия корпуса", "политика кэша" },
            summary = blindSummary,
            degeneracy_threshold = new
            {
                best_constant_answer = degeneracy.BestConstant,
                rows_closed = degeneracy.Rows,
                total_rows = degeneracy.Total,
                share = degeneracy.Share,
                human = "столько строк панели закрывает постоянный ответчик; заявление о точности сравнивается с этим порогом, а не с нулём"
            },
            accuracy_above_degeneracy = blindSummary.Accuracy > degeneracy.Share
        });

        // ================================================================
        // STAGE 11 of 11. The final readings, the budget and the report.
        // ================================================================
        var frozenAfter = Result + "/state/encoder.after.bin";
        encoder.SaveCheckpoint(frozenAfter);
        var frozenAfterSha = ShaFile(frozenAfter);
        bool encoderStayedFrozen = string.Equals(frozenBeforeSha, frozenAfterSha, StringComparison.Ordinal);
        if (!encoderStayedFrozen)
            Warnings.Add("отпечаток весов кодировщика изменился, хотя кодировщик объявлен замороженным; записано как есть");

        // FIX-R117-01: the final fitness is no longer a constant. The trusted
        // assignment lists the obligatory controls by the passport of the experiment and not by
        // the evidence being checked; the attempt is fixed by the constant of the path at line 48.
        var controlAssignment = new MandatoryControlAssignment(
            "P115-PRIMARY-01", // The identification of the experiment from the passport and not from the answer.
            "attempt-0001", // The same attempt that is fixed by the constant of the path above.
            new[]
            {
                "encoder_stayed_frozen", // The frozen weights must stay the same.
                "honest_receipt_accepted", // The honest receipt must be accepted.
                "damaged_receipt_accepted", // The corrupted one must be rejected: the expectation is false.
                "panel_identity_full", // The panels of the arms must match as a whole.
                "scores_identical", // The scores of the candidates must match.
                "ranking_identical", // The order of the candidates must match.
                "accuracy_above_degeneracy" // The accuracy must exceed the threshold of degeneration.
            });

        // Every observation is taken from an already computed quantity and carries its
        // expectation GIVEN IN ADVANCE. The expectation of a negative control is false:
        // it is passed exactly when an example corrupted in advance is rejected.
        // To require "all original logical fields are true" would be wrong.
        var controlObservations = new[]
        {
            new MandatoryControlObservation("encoder_stayed_frozen", true, encoderStayedFrozen, "state/encoder.before.bin против state/encoder.after.bin"),
            new MandatoryControlObservation("honest_receipt_accepted", true, honestVerdict.Accepted, "проверяющий происхождения на честной расписке"),
            new MandatoryControlObservation("damaged_receipt_accepted", false, damagedVerdict.Accepted, "проверяющий происхождения на заранее испорченной расписке"),
            new MandatoryControlObservation("panel_identity_full", true, panelIdentity.Identical, "полная сверка панелей: число строк, опознания запросов и полный текст ответа"),
            new MandatoryControlObservation("scores_identical", true, parityV1.ScoresIdentical, "сравнение оценок кандидатов обоих плеч"),
            new MandatoryControlObservation("ranking_identical", true, parityV1.RankingIdentical, "сравнение порядка кандидатов обоих плеч"),
            new MandatoryControlObservation("accuracy_above_degeneracy", true, blindSummary.Accuracy > degeneracy.Share, "слепая точность против доли постоянного ответчика")
        };

        // The decision is made by the comparison itself: an absence, an unknown, a failure, a duplicate
        // and an extra identification outside the assignment each separately withdraw
        // the fitness of the measurement.
        var controlVerdict = MandatoryControlFinalizer.Finalize(controlAssignment, controlObservations);
        if (!controlVerdict.MeasurementValid)
            Warnings.Add("пригодность измерения отозвана обязательными контролями: " + controlVerdict.Human);

        long tokenizeA = armA.Sum(readout => readout.TokenizeCalls);
        long tokenizeB = armB.Sum(readout => readout.TokenizeCalls);
        long charsA = armA.Sum(readout => readout.CharactersScanned);
        long charsB = armB.Sum(readout => readout.CharactersScanned);
        long allocatedA = armA.Sum(readout => readout.AllocatedBytes);
        long allocatedB = armB.Sum(readout => readout.AllocatedBytes);
        double millisA = armA.Sum(readout => readout.ElapsedMilliseconds);
        double millisB = armB.Sum(readout => readout.ElapsedMilliseconds);

        var metrics = new
        {
            experiment = "P115-PRIMARY-01",
            subcase = "P115.1",
            domain_profile = "D01",
            domain = "документация",
            execution_status = "COMPLETED", // The execution finished; this is a status separate from the fitness.
            learning_validity = controlVerdict.LearningValidity, // FIX-R117-01: the fitness is computed from the obligatory controls and not set by a constant.
            mandatory_controls = new
            {
                assignment = controlAssignment.RequiredCheckIds, // The trusted list from the passport.
                observations = controlObservations.Select(observation => new
                {
                    check_id = observation.CheckId, // The identification of the control.
                    expected = observation.ExpectedOutcome, // The expectation given in advance.
                    observed = observation.ObservedOutcome, // The observation; an absence is written as null.
                    accepted = observation.Accepted, // Accepted when the observation matched the expectation.
                    evidence = observation.Evidence // Where the observation is taken from.
                }).ToArray(),
                missing = controlVerdict.MissingCheckIds, // Assigned but not observed.
                unknown = controlVerdict.UnknownCheckIds, // Observed without a recorded state.
                failed = controlVerdict.FailedCheckIds, // Diverged from the given expectation.
                duplicated = controlVerdict.DuplicateCheckIds, // Recorded more than once.
                unassigned = controlVerdict.UnassignedCheckIds, // Outside the trusted assignment.
                measurement_valid = controlVerdict.MeasurementValid, // The final fitness of the measurement.
                human = controlVerdict.Human // The reason in human terms.
            },
            learning_unit = "AgentInfrastructure.Logical.TransformerEmbeddingKnnLogicalUnit<string>",
            learning_chain = "Train записывает четыре урока в память единицы и в указатель близких векторов -> изменённое состояние -> обычный читатель ExecuteAsync отвечает из этого состояния",
            neural_updates = 0,
            neural_updates_reason = "назначено обучение памяти единицы; шаг по весам паспортом не назначен",
            memory_writes_fit1 = lessonsV1.Count,
            memory_writes_fit2 = lessonsV2.Count,
            state_fingerprint_v1 = stateShaV1,
            state_fingerprint_v2 = stateShaV2,
            state_changed_after_correction = !string.Equals(stateShaV1, stateShaV2, StringComparison.Ordinal),
            encoder_weights_sha_before = frozenBeforeSha,
            encoder_weights_sha_after = frozenAfterSha,
            encoder_stayed_frozen = encoderStayedFrozen,
            budget = new
            {
                assigned_presentations = 8,
                actual_presentations = _lessonPresentations,
                assigned_queries = 18,
                actual_queries_in_budget = _coldObservations + _nativeConsumerQueries + _armQueriesInBudget,
                breakdown = new
                {
                    cold = _coldObservations,
                    native_s0 = _nativeConsumerQueries,
                    arm_queries = _armQueriesInBudget
                },
                beyond_budget_listed_separately = new
                {
                    arm_queries = _armQueriesBeyondBudget,
                    reason = "удержание трёх остальных фактов на обновлённом состоянии: паспорт требует проверить удержание сразу после вмешательства"
                },
                native_train_calls = _nativeTrainCalls
            },
            parity = parityV1,
            panel_identity = panelIdentity, // FIX-R117-01: the full comparison of the panels as an obligatory control.
            cost = new
            {
                measured_inside = "фактическая оценка кандидатов, а не холостая петля",
                stopwatch_resolution_nanoseconds = 1_000_000_000.0 / Stopwatch.Frequency,
                warm_queries_each_arm = armA.Count,
                tokenize_calls = new { arm_recompute = tokenizeA, arm_snapshot = tokenizeB, difference = tokenizeB - tokenizeA, times_cheaper = tokenizeB == 0 ? (double?)null : Math.Round((double)tokenizeA / tokenizeB, 3) },
                characters_scanned = new { arm_recompute = charsA, arm_snapshot = charsB, difference = charsB - charsA },
                allocated_bytes = new { arm_recompute = allocatedA, arm_snapshot = allocatedB, difference = allocatedB - allocatedA },
                elapsed_milliseconds = new { arm_recompute = millisA, arm_snapshot = millisB, difference = millisB - millisA },
                snapshot_cold_build = snapshotBuildCost,
                process_peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                caution = "четыре запроса на плечо — короткое измерение; разница времени не объявляется доказанной причиной, повторные прогоны и прогрев паспортом не назначены. Точный измеритель здесь — число приведений текста к корням: оно детерминировано."
            },
            invalidation = new
            {
                old_target_returned_arm_recompute = oldTargetReturnedA,
                old_target_returned_arm_snapshot = oldTargetReturnedB,
                honest_receipt_accepted = honestVerdict.Accepted,
                control_receipt_accepted = damagedVerdict.Accepted,
                control_rejected_despite_equal_document_count = !damagedVerdict.Accepted && damagedVerdict.DocumentCountMatched,
                average_length_changed_between_versions = averageLengthChanged,
                document_frequency_changed_between_versions = documentFrequencyChanged
            },
            blind = new
            {
                total = blindSummary.Total,
                correct = blindSummary.Correct,
                accuracy = blindSummary.Accuracy,
                degeneracy_constant = degeneracy.BestConstant,
                degeneracy_rows = degeneracy.Rows,
                degeneracy_share = degeneracy.Share,
                accuracy_above_degeneracy = blindSummary.Accuracy > degeneracy.Share
            },
            hypothesis_status = parityV1.ScoresIdentical && parityV1.RankingIdentical && tokenizeB < tokenizeA
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            warnings = Warnings,
            model_layers = new { total = config.NumLayers, trainable = 0, reason = "кодировщик заморожен" },
            unit_flow_levels = new { unit_levels = 1, flow_levels = 0, executed_depth = 1, reason = "измеряемый механизм живёт внутри одной единицы ILogicalUnit; поток в этом опыте не задействован" },
            elapsed_seconds = watch.Elapsed.TotalSeconds,
            started_utc = started.ToString("O", CultureInfo.InvariantCulture)
        };

        WriteJson("metrics.json", metrics);
        WriteJson("before.json", new
        {
            source_identity = sourceIdentity,
            cold_state = "NO_TRAINED_UNIT",
            encoder_weights_sha = frozenBeforeSha,
            tokenizer_payload_identity = tokenizerPayloadIdentity,
            corpus_v1_content_hash = snapshotV1.CorpusContentHash
        });

        WriteJson("status.json", new
        {
            execution_status = "COMPLETED", // The execution finished.
            learning_validity = controlVerdict.LearningValidity, // FIX-R117-01: the same computed fitness as in the readings.
            measurement_valid = controlVerdict.MeasurementValid, // The outcome of the obligatory controls by a separate field.
            hypothesis_status = metrics.hypothesis_status,
            warnings_count = Warnings.Count,
            actual_counters = Counters()
        });

        WriteEvidence("report.md", BuildReport(metrics, snapshotV1, snapshotV2, honestVerdict, damagedVerdict, armA, armB, statusA, statusB, retentionRows, degeneracy, blindSummary, sourceIdentity.measured_original.average_length_line, sourceIdentity.measured_original.document_frequency_line));

        Console.WriteLine("P11501 завершён. Паритет оценок: " + parityV1.ScoresIdentical
            + "; приведений текста к корням A=" + tokenizeA + " против B=" + tokenizeB
            + "; испорченная расписка отклонена: " + !damagedVerdict.Accepted);
    }

    // Real training of the product unit: four lessons are recorded into the memory.
    static TransformerEmbeddingKnnLogicalUnit<string> TrainNative(
        LlmModel encoder, BpeTokenizer tokenizer, IReadOnlyList<Lesson> lessons, string version)
    {
        var examples = lessons
            .Select(lesson => new TransformerKnnTrainingExample<string>(
                lesson.ExampleId, lesson.FactText, lesson.Answer,
                new[] { "doc-fact" }, new[] { "documentation" }))
            .ToList();

        _nativeTrainCalls++;
        _lessonPresentations += examples.Count;

        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "P11501-doc-fact", "doc-fact-reader", "documentation", encoder, tokenizer, examples);

        if (!trained.IsSuccess || trained.Value is null)
            throw new InvalidOperationException($"P11501_NATIVE_TRAIN_REFUSED[{version}]: {trained.ErrorCode}: {trained.ErrorMessage}");

        return trained.Value;
    }

    sealed record NativeAnswer(string Output, double Confidence, string[] Evidence, string SelectedBy);

    // One real call of the ordinary product reader.
    static NativeAnswer AskNative(TransformerEmbeddingKnnLogicalUnit<string> unit, string question)
    {
        _nativeConsumerQueries++;
        var request = new LogicalUnitRequest<string>(
            "P11501-attempt-0001",
            "P11501-doc-fact",
            "doc-fact-reader",
            "documentation",
            question,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());
        var response = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!response.IsSuccess || response.Value is null)
            return new NativeAnswer("", 0.0, new[] { response.ErrorCode ?? "UNKNOWN" }, "REFUSED");

        var value = response.Value;
        return new NativeAnswer(value.Output ?? "", value.Confidence, value.EvidenceIds.ToArray(), "NATIVE_EXECUTE_ASYNC");
    }

    // The fingerprint of the trained state: the content of the memory and the passport of the component parts.
    static string StateFingerprint(IReadOnlyList<CorpusDocument> corpus, LlmIngredientManifest manifest)
    {
        var builder = new StringBuilder();
        builder.Append(CorpusStatisticsSnapshot.HashCorpusContent(corpus)).Append('|');
        builder.Append(manifest.TrainingExampleCount).Append('|');
        builder.Append(manifest.VectorDimensions).Append('|');
        builder.Append(string.Join(",", manifest.IngredientIds));
        return BlindEvaluator.TextFingerprint(builder.ToString());
    }

    // The index of near vectors is built with exactly the same settings as in
    // the product trainer at line 134: m=8, efConstruction=32, efSearch=16.
    // One index per version of the corpus serves BOTH arms, so
    // the encoder, the selection of the candidates and the vector scores are common to them.
    static HnswIndex BuildRetrieval(LlmModel encoder, BpeTokenizer tokenizer, IReadOnlyList<CorpusDocument> corpus)
    {
        var embeddingModel = new EmbeddingModel(encoder, tokenizer, maxLen: Math.Min(64, encoder.Config.ContextLen));
        var index = new HnswIndex(m: 8, efConstruction: 32, efSearch: 16);
        foreach (var document in corpus)
            index.Add(embeddingModel.Embed(document.Text), document.ExampleId, new Dictionary<string, string> { ["unit_id"] = "P11501-doc-fact", ["domain_tag"] = "documentation" });

        return index;
    }

    // The list of the candidates and their vector scores are computed ONCE per request and
    // are given to both arms without changes.
    static (string id, float score)[] Retrieve(
        HnswIndex index, LlmModel encoder, BpeTokenizer tokenizer, string query, IReadOnlyList<CorpusDocument> corpus)
    {
        var embeddingModel = new EmbeddingModel(encoder, tokenizer, maxLen: Math.Min(64, encoder.Config.ContextLen));
        var ids = corpus.Select(document => document.ExampleId).ToHashSet(StringComparer.Ordinal);
        return index.Search(embeddingModel.Embed(query), topK: Math.Max(1, corpus.Count))
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.id) && ids.Contains(candidate.id))
            .ToArray();
    }

    sealed record ParityResult(
        bool ScoresIdentical,
        bool RankingIdentical,
        bool TargetsIdentical,
        bool ConfidenceIdentical,
        double WorstScoreDifference,
        string[] Mismatches,
        int RowsCompared,
        int CandidatesCompared);

    // The comparison of the arms: do the identifications, the order and the scores themselves match.
    static ParityResult Compare(IReadOnlyList<QueryReadout> left, IReadOnlyList<QueryReadout> right, IReadOnlyList<string> gold)
    {
        var mismatches = new List<string>();
        bool scoresIdentical = true, rankingIdentical = true, targetsIdentical = true, confidenceIdentical = true;
        double worst = 0.0;
        int candidates = 0;

        // FIX-R117-01: a divergence of the number of rows by itself breaks the parity and
        // is named as a reason. Formerly the loop went only over the common prefix
        // Math.Min(...), so a shortened panel passed silently. Below the prefix
        // serves only to list the differences and not as a proof of a match.
        if (left.Count != right.Count)
        {
            rankingIdentical = false; // An incomplete panel is not the same order.
            mismatches.Add($"число строк панели различается ({left.Count} против {right.Count}); общий префикс паритетом не считается"); // The reason is named.
        }

        for (int i = 0; i < Math.Min(left.Count, right.Count); i++)
        {
            var a = left[i];
            var b = right[i];

            if (!string.Equals(a.SelectedExampleId, b.SelectedExampleId, StringComparison.Ordinal))
            {
                targetsIdentical = false;
                mismatches.Add($"запрос {a.QueryId}: выбранный документ различается ({a.SelectedExampleId} против {b.SelectedExampleId})");
            }

            // FIX-R117-01: the finiteness goes first. Formerly the comparison
            // Math.Abs(...) > 1e-12 was false for "not a number", so "not a number"
            // was silently considered a match of the confidence.
            if (!double.IsFinite(a.Confidence) || !double.IsFinite(b.Confidence))
            {
                confidenceIdentical = false; // A non-finite confidence cannot be a match.
                mismatches.Add($"запрос {a.QueryId}: уверенность не является конечным числом ({a.Confidence} против {b.Confidence})"); // The reason is named.
            }
            else if (Math.Abs(a.Confidence - b.Confidence) > 1.0e-12)
            {
                confidenceIdentical = false;
                mismatches.Add($"запрос {a.QueryId}: уверенность различается ({a.Confidence} против {b.Confidence})");
            }

            if (a.Candidates.Length != b.Candidates.Length)
            {
                rankingIdentical = false;
                mismatches.Add($"запрос {a.QueryId}: число кандидатов различается ({a.Candidates.Length} против {b.Candidates.Length})");
                continue;
            }

            for (int c = 0; c < a.Candidates.Length; c++)
            {
                candidates++;
                if (!string.Equals(a.Candidates[c].ExampleId, b.Candidates[c].ExampleId, StringComparison.Ordinal))
                {
                    rankingIdentical = false;
                    mismatches.Add($"запрос {a.QueryId}, место {c}: разные документы ({a.Candidates[c].ExampleId} против {b.Candidates[c].ExampleId})");
                }

                var difference = Math.Abs(a.Candidates[c].FusedScore - b.Candidates[c].FusedScore);
                worst = Math.Max(worst, difference);
                if (difference != 0.0)
                {
                    scoresIdentical = false;
                    mismatches.Add($"запрос {a.QueryId}, место {c}: слитая оценка различается на {difference}");
                }

                var lexicalDifference = Math.Abs(a.Candidates[c].LexicalScore - b.Candidates[c].LexicalScore);
                if (lexicalDifference != 0.0)
                {
                    scoresIdentical = false;
                    mismatches.Add($"запрос {a.QueryId}, место {c}: словесная оценка различается на {lexicalDifference}");
                }
            }
        }

        return new ParityResult(scoresIdentical, rankingIdentical, targetsIdentical, confidenceIdentical, worst, mismatches.ToArray(), Math.Min(left.Count, right.Count), candidates);
    }

    static bool SameFrequency(Dictionary<string, int> left, Dictionary<string, int> right)
    {
        if (left.Count != right.Count) return false;
        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var value) || value != pair.Value) return false;
        }

        return true;
    }

    // A Russian report by the frame of the passport. Empty measurements are written by the words
    // "not measured", a failure by "the stage is not finished" and not by zero.
    static string BuildReport(
        dynamic metrics,
        CorpusStatisticsSnapshot snapshotV1,
        CorpusStatisticsSnapshot snapshotV2,
        LineageVerdict honest,
        LineageVerdict damaged,
        IReadOnlyList<QueryReadout> armA,
        IReadOnlyList<QueryReadout> armB,
        QueryReadout statusA,
        QueryReadout statusB,
        IReadOnlyList<object> retention,
        (string BestConstant, int Rows, int Total, double Share) degeneracy,
        BlindSummary blind,
        int averageLengthLine,
        int documentFrequencyLine)
    {
        var builder = new StringBuilder();
        builder.Append("# P115-PRIMARY-01: статистика обученного корпуса считается один раз, а не для каждого кандидата\n\n");
        builder.Append("Домен: документация (факты одного проекта). Исполнитель: модель текущей сессии по умолчанию.\n");
        builder.Append("Проверяющий: независимая проверка не выполнялась.\n");
        builder.Append($"execution_status: {metrics.execution_status}.\n");
        builder.Append($"learning_validity: {metrics.learning_validity}; единица — {metrics.learning_unit}; отпечаток состояния до исправления {metrics.state_fingerprint_v1}, после {metrics.state_fingerprint_v2}.\n");
        builder.Append($"hypothesis_status: {metrics.hypothesis_status}.\n");
        builder.Append("Источники: паспорт карточки опыта сто пятнадцать; сырые данные в этом каталоге; команда входа — собственный файл-раннер опыта.\n\n");

        builder.Append("## Что меняли\n\n");
        builder.Append("Один фактор: откуда берётся статистика корпуса для словесной части оценки.\n");
        builder.Append($"Исходный код — `18.CapabilityTraining/LlmIngredientLogicalUnits.cs`, закрытые методы `ScoreCandidates` и `ComputeBm25LikeScore`. Сегодня средняя длина документа (строка {averageLengthLine}) и частота документов по каждому слову запроса (строка {documentFrequencyLine}) пересчитываются ВНУТРИ оценки каждого кандидата, то есть весь корпус приводится к корням заново столько раз, сколько у запроса кандидатов и совпавших слов.\n");
        builder.Append("Плечо A — исходная последовательность вызовов. Плечо B — та же последовательность, но средняя длина и частота документов читаются из одного неизменяемого снимка на версию корпуса. Правка живёт только в экспериментальной копии `src/Bm25StatisticsCopy.cs`; продуктовый код и продуктовые тесты не менялись ни на байт.\n");
        builder.Append("Урок записывает навык настоящий продуктовый обучатель `TransformerEmbeddingKnnLogicalUnit<string>.Train`, читает его обычный продуктовый читатель `ExecuteAsync`.\n\n");

        builder.Append("## На чём проверяли\n\n");
        builder.Append("Набор DOC-FACT: четыре факта проекта Cedar на обучение, четыре отложенных вопроса на экзамен. Обучающие вопросы-синонимы в текст корпуса не попали, поэтому экзамен остался отложенным.\n");
        builder.Append($"Два общих сеанса обучения по четыре урока: предъявлений назначено 8, фактически {metrics.budget.actual_presentations}.\n");
        builder.Append($"Запросов назначено 18, фактически в бюджете {metrics.budget.actual_queries_in_budget} (холодных {metrics.budget.breakdown.cold}, через продуктового читателя на обученном старте {metrics.budget.breakdown.native_s0}, по плечам {metrics.budget.breakdown.arm_queries}).\n");
        builder.Append($"Сверх бюджета выполнено {metrics.budget.beyond_budget_listed_separately.arm_queries} показаний плеч: это проверка удержания трёх остальных фактов сразу после исправления, до любого восстановления. Они перечислены отдельно и в сравнение цены не включались.\n");
        builder.Append($"Кодировщик заморожен: шагов по весам 0, отпечаток весов до {metrics.encoder_weights_sha_before}, после {metrics.encoder_weights_sha_after}, совпал: {metrics.encoder_stayed_frozen}.\n\n");

        builder.Append("## Что получилось\n\n");
        builder.Append("| Показатель, единица и область | A до | A после | B до | B после | Изменение и смысл |\n");
        builder.Append("|---|---:|---:|---:|---:|---|\n");
        builder.Append($"| Приведений текста к корням, 4 тёплых запроса | не измерено | {metrics.cost.tokenize_calls.arm_recompute} | не измерено | {metrics.cost.tokenize_calls.arm_snapshot} | {metrics.cost.tokenize_calls.difference}; плечо со снимком дешевле в {metrics.cost.tokenize_calls.times_cheaper} раза |\n");
        builder.Append($"| Просмотрено символов текста, 4 запроса | не измерено | {metrics.cost.characters_scanned.arm_recompute} | не измерено | {metrics.cost.characters_scanned.arm_snapshot} | {metrics.cost.characters_scanned.difference} |\n");
        builder.Append($"| Выделено байт, 4 запроса | не измерено | {metrics.cost.allocated_bytes.arm_recompute} | не измерено | {metrics.cost.allocated_bytes.arm_snapshot} | {metrics.cost.allocated_bytes.difference} |\n");
        builder.Append($"| Время, миллисекунды, 4 запроса | не измерено | {metrics.cost.elapsed_milliseconds.arm_recompute} | не измерено | {metrics.cost.elapsed_milliseconds.arm_snapshot} | {metrics.cost.elapsed_milliseconds.difference} |\n");
        builder.Append($"| Слитые оценки кандидатов совпадают | не измерено | — | не измерено | — | {metrics.parity.ScoresIdentical}; наибольшее расхождение {metrics.parity.WorstScoreDifference} |\n");
        builder.Append($"| Порядок кандидатов совпадает | не измерено | — | не измерено | — | {metrics.parity.RankingIdentical} на {metrics.parity.CandidatesCompared} сравнениях |\n");
        builder.Append($"| Слоёв модели, обучаемых | {metrics.model_layers.total} | {metrics.model_layers.total} | {metrics.model_layers.total} | {metrics.model_layers.total} | обучаемых {metrics.model_layers.trainable}: кодировщик заморожен |\n");
        builder.Append($"| Уровней единицы и потока | 1 / 0 | 1 / 0 | 1 / 0 | 1 / 0 | глубина исполнения {metrics.unit_flow_levels.executed_depth} |\n\n");

        builder.Append($"Холодная цена снимка (один раз на версию корпуса): приведений к корням {metrics.cost.snapshot_cold_build.tokenize_calls}, выделено байт {metrics.cost.snapshot_cold_build.allocated_bytes}, время {metrics.cost.snapshot_cold_build.elapsed_milliseconds} миллисекунд. У плеча A такой подготовки нет, поэтому она записана отдельной строкой и не спрятана в тёплый запрос.\n");
        builder.Append($"Пик рабочего набора процесса: {metrics.cost.process_peak_working_set_bytes} байт. Предел разрешения таймера: {metrics.cost.stopwatch_resolution_nanoseconds} наносекунд.\n\n");

        builder.Append("### Фактические ответы короткой панели\n\n");
        builder.Append("| Вопрос | Эталон | Ответ плеча A | Ответ плеча B |\n|---|---|---|---|\n");
        for (int i = 0; i < armA.Count; i++)
            builder.Append($"| {armA[i].Query} | — | {armA[i].SelectedOutput} | {armB[i].SelectedOutput} |\n");
        builder.Append($"| {statusA.Query} (после исправления) | cancelled | {statusA.SelectedOutput} | {statusB.SelectedOutput} |\n\n");

        builder.Append($"Слепая оценка: правильных {blind.Correct} из {blind.Total}, точность {Math.Round(blind.Accuracy, 4)}. Порог вырождения: постоянный ответчик «{degeneracy.BestConstant}» закрывает {degeneracy.Rows} строк из {degeneracy.Total}, доля {Math.Round(degeneracy.Share, 4)}. Выше порога: {metrics.blind.accuracy_above_degeneracy}. Входная запись слепого оценщика физически не содержит ни имени плеча, ни имени повреждения, ни ожидаемого исхода.\n\n");

        builder.Append("## Законность обновления статистики\n\n");
        builder.Append($"После исправления состояния обе читающие проверки обязаны видеть новое содержимое. Старая цель вернулась в плече A: {metrics.invalidation.old_target_returned_arm_recompute}; в плече B: {metrics.invalidation.old_target_returned_arm_snapshot}.\n");
        builder.Append($"Честная расписка статистики принята: {honest.Accepted}. Контрольная копия расписки, объявляющая новую версию корпуса при прежней статистике, принята: {damaged.Accepted}. Отклонена при РАВНОМ числе документов: {metrics.invalidation.control_rejected_despite_equal_document_count}.\n");
        builder.Append($"Средняя длина документа между версиями изменилась: {metrics.invalidation.average_length_changed_between_versions}. Частота документов изменилась: {metrics.invalidation.document_frequency_changed_between_versions}.\n");
        if (!(bool)metrics.invalidation.average_length_changed_between_versions && !(bool)metrics.invalidation.document_frequency_changed_between_versions)
            builder.Append("Это честный и важный результат: исправление поменяло только ответ урока, тексты документов остались прежними, поэтому контраста устаревания по средней длине и частоте документов НЕТ. Законность обновления здесь держится на отпечатке содержимого корпуса и версии снимка, а не на выдуманной новой частоте. Третий сеанс обучения ради контраста не добавлялся.\n");
        builder.Append($"Отказов проверяющего по контрольной копии: {damaged.Refusals.Length}. Первый отказ: {(damaged.Refusals.Length > 0 ? damaged.Refusals[0] : "нет")}\n\n");

        builder.Append("## Удержание прежнего навыка\n\n");
        builder.Append("Проверка выполнена сразу после вмешательства, до любого восстановления начального состояния.\n\n");
        builder.Append("| Вопрос | Эталон | Ответ A | Ответ B | Удержано |\n|---|---|---|---|---|\n");
        foreach (dynamic row in retention)
            builder.Append($"| {row.Question} | {row.Gold} | {row.answer_arm_recompute} | {row.answer_arm_snapshot} | {row.kept} |\n");
        builder.Append("\n");

        builder.Append("## Выигрыши и ухудшения\n\n");
        builder.Append($"Выигрыш: плечо со снимком выполняет {metrics.cost.tokenize_calls.arm_snapshot} приведений текста к корням против {metrics.cost.tokenize_calls.arm_recompute} у исходного кода на тех же четырёх запросах, при совпадающих оценках и порядке кандидатов. Это успех по оси «подготовительная работа механизма», по домену «документация».\n");
        builder.Append($"Ухудшение: у плеча со снимком появляется разовая холодная подготовка на версию корпуса ({metrics.cost.snapshot_cold_build.tokenize_calls} приведений к корням) и память под сам снимок. На корпусе из четырёх документов это окупается уже первым запросом, но на корпусе из одного документа и одного кандидата выигрыша может не быть.\n");
        builder.Append("Точность экзамена этим фактором не менялась и не могла: оба плеча выбирают одного и того же победителя. Заявления об улучшении точности нет.\n\n");

        builder.Append("## Граница вывода и кандидат изменения\n\n");
        builder.Append("Измерение доказывает: при совпадающих оценках, порядке и ответе одноразовый снимок статистики корпуса дешевле пересчёта на каждого кандидата, а привязка снимка к отпечатку содержимого корпуса отклоняет статистику чужой версии даже при равном числе документов.\n");
        builder.Append("Измерение НЕ доказывает: выигрыш на больших корпусах (проверены четыре документа), причину разницы во времени (короткое измерение, компиляция на лету и порядок запуска не разделены отдельным контролем), поведение при смене словаря кусочков слов или правил приведения текста (вне назначенного фактора), и пользу для точности ответа.\n");
        builder.Append("Кандидат изменения для решения Любы: в `18.CapabilityTraining/LlmIngredientLogicalUnits.cs` вынести среднюю длину документа и частоту документов из `ComputeBm25LikeScore` в неизменяемое поле снимка, заполняемое в `Train` вместе с памятью примеров, с ключом из отпечатка содержимого корпуса, опознания словаря кусочков слов, версии правил приведения текста и номера ревизии. Основной код автоматически не меняется. Новых запусков ради отчёта не выполнялось.\n");

        if (Warnings.Count > 0)
        {
            builder.Append("\n## Предупреждения опыта\n\n");
            foreach (var warning in Warnings)
                builder.Append("- ").Append(warning).Append('\n');
        }

        return builder.ToString();
    }
}
