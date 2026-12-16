// Experiment one hundred and twenty. The executable program of the experiment.
//
// WHAT THIS EXPERIMENT CHECKS, IN HUMAN WORDS. Before training the product compresses
// the names of C# methods into words and throws out the function words. In the list of function
// words two negations, "not" and "no", stand together with "a", "the" and "is". Because
// of this the name of the method IsNotEmpty turns into one word "empty", that is,
// becomes indistinguishable from the name IsEmpty. The experiment measures exactly one thing: if these
// two negations are left, do they reach the memory of transitions and its ordinary
// answer, and at what price.
//
// THE TRAINING CHAIN OF THE EXPERIMENT (obligatory by the card):
//   the source of words: the product compressor of meaning
//                    (35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs)
//   the trained part: the product memory of transitions, the training of a counting table
//                    (12.SemanticCompiler/Prediction/NgramPredictor.cs:103 Train)
//   the state: the same counting table, it is saved in results/.../state
//   the ordinary answerer: the product Predict of the same class (the same place, line 125)
// The measurement "before training" is taken from a cold instance, "after training"
// after a real training. Zero into zero is not called a training result.
//
// WHY THE TRAINING GOES BY FILES AND NOT BY A GLUED TEXT. The passport requires
// transitions only INSIDE a file. The product experiment E15 glues all files into
// one text (E15SemanticTokenizer.cs:27) and thereby creates transitions across
// the boundary of a file that are not in the code. Here a separate service boundary
// word is put between the files: the product training counts the transitions itself, but not
// a single pair "the last word of a file → the first word of the next file"
// arises. The transitions with the boundary are marked as service ones and do not enter the laws.

using System.Text;
using System.Text.Json;
using ExperimentsV2;
using SemanticCompiler.Prediction;

namespace P12001Experiment;

// One training file of the experiment: a short C# source and its name.
internal sealed record FixtureFile(string FileId, string Source);

// One task of the check: the prompt word and the literal expected answer from the card.
internal sealed record ExamTask(string Prefix, string LiteralGold, string Purpose);

internal static class Program
{
    // The directory of the host of the experiment.
    private const string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12001";

    // The service boundary word between files. There can be no such word
    // in C# code: it begins with a control character.
    private const string FileBoundary = "\u0002FILE_BOUNDARY";

    // The training set assigned by the passport: four independent fragments of C#.
    private static readonly FixtureFile[] Fixture =
    [
        new("f1", "class A{void IsNotEmpty(){}}"),
        new("f2", "class B{void HasNoItems(){}}"),
        new("f3", "class C{void SaveFile(){}}"),
        new("f4", "class D{void LoadFile(){}}"),
    ];

    // The four tasks of the check with literal references assigned by the passport.
    private static readonly ExamTask[] Exam =
    [
        new("not",  "empty", "сохранённое отрицание: какое слово идёт после not"),
        new("no",   "item",  "сохранённое отрицание: какое слово идёт после no"),
        new("save", "file",  "положительный контроль: какое слово идёт после save"),
        new("load", "file",  "положительный контроль: какое слово идёт после load"),
    ];

    // The counter of ALL physical calls of the ordinary answerer. The budget of the passport is
    // not more than twenty.
    private static int _predictCalls;

    private static int Main(string[] args)
    {
        var attempt = args.Length > 0 && args[0].Length > 0 ? args[0] : "attempt-0001";
        var resultDir = $"{HostDir}/results/{attempt}";
        var stateDir = $"{resultDir}/state";
        Directory.CreateDirectory(resultDir);
        Directory.CreateDirectory(stateDir);

        var started = DateTime.UtcNow;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: false);

        try
        {
            var status = Run(resultDir, stateDir);
            stopwatch.Stop();

            var allocatedAfter = GC.GetTotalAllocatedBytes(precise: false);
            using var self = System.Diagnostics.Process.GetCurrentProcess();

            WriteJson($"{resultDir}/exit.json", new
            {
                status = status.Code,
                exit_code = status.ExitCode,
                human = status.Human,
                started_utc = started.ToString("o"),
                finished_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = stopwatch.Elapsed.TotalSeconds,
                allocated_bytes = allocatedAfter - allocatedBefore,
                retained_heap_bytes = GC.GetTotalMemory(forceFullCollection: false),
                process_peak_working_set_bytes = self.PeakWorkingSet64,
                predict_calls_total = _predictCalls,
                predict_calls_budget = 20,
            });

            Console.WriteLine($"P12001 {status.Code}: {status.Human}");
            return status.ExitCode;
        }
        catch (Exception error)
        {
            stopwatch.Stop();
            WriteJson($"{resultDir}/exit.json", new
            {
                status = "FAILED_WITH_EXCEPTION",
                exit_code = 1,
                human = "этап не завершён: программа опыта упала",
                exception_type = error.GetType().FullName,
                exception_message = error.Message,
                exception_stack = error.StackTrace,
                started_utc = started.ToString("o"),
                finished_utc = DateTime.UtcNow.ToString("o"),
                elapsed_seconds = stopwatch.Elapsed.TotalSeconds,
                predict_calls_total = _predictCalls,
            });
            Console.Error.WriteLine($"P12001 FAILED_WITH_EXCEPTION: {error.Message}");
            return 1;
        }
    }

    private sealed record RunStatus(string Code, int ExitCode, string Human);

    private static RunStatus Run(string resultDir, string stateDir)
    {
        // ── Stage 1. The streams of words BEFORE any training ───────────────────────────
        // The card requires: before training print the real streams of words and compare
        // the literal references with an independent rule of cutting the endings.

        var level0 = Fixture.Select(f => SemanticTokenizerPipeline.Level0Tokens(f.Source)).ToList();
        var productLevel1 = Fixture.Select(f => SemanticTokenizerPipeline.Level1Tokens(f.Source)).ToList();
        var mirrorLevel1 = Fixture.Select(f => NegationKeepingLevel1Copy.Level1TokensProductMirror(f.Source)).ToList();
        var armBLevel1 = Fixture.Select(f => NegationKeepingLevel1Copy.Level1TokensKeepingNegation(f.Source)).ToList();

        // The comparison of the copy with the product: the stream of arm A must match the product one
        // word for word. This is a check of the faithfulness of the copy and not a result of the experiment.
        var mirrorMismatches = new List<string>();
        for (var i = 0; i < Fixture.Length; i++)
            if (!productLevel1[i].SequenceEqual(mirrorLevel1[i], StringComparer.Ordinal))
                mirrorMismatches.Add(
                    $"{Fixture[i].FileId}: продукт [{string.Join(' ', productLevel1[i])}], копия [{string.Join(' ', mirrorLevel1[i])}]");

        // An independent check of the literal references by the rule Stem from the product.
        // It is performed BEFORE training: the reference is not edited after the results.
        var goldChecks = Exam.Select(task =>
        {
            var stemmedGold = SemanticTokenizerPipeline.Stem(task.LiteralGold);
            // The reference must be the word that really appears in
            // the stream after the compression. We look for it among the words of arm B.
            var presentInStreams = armBLevel1.Any(s => s.Contains(task.LiteralGold, StringComparer.Ordinal));
            var stemOfSourceWord = FindSourceWordFor(task, level0, armBLevel1);
            return new
            {
                prefix = task.Prefix,
                literal_gold = task.LiteralGold,
                stem_of_literal_gold = stemmedGold,
                literal_gold_present_in_token_streams = presentInStreams,
                actual_stream_word_after_prefix = stemOfSourceWord,
                verdict = presentInStreams && stemOfSourceWord == task.LiteralGold
                    ? "FIXTURE_OK"
                    : "INVALID_FIXTURE",
                human = presentInStreams && stemOfSourceWord == task.LiteralGold
                    ? "буквальный эталон совпадает со словом, которое правило отрезания окончаний реально даёт"
                    : "буквальный эталон НЕ совпадает со словом, которое правило отрезания окончаний реально даёт",
            };
        }).ToList();

        var invalidFixtureRows = goldChecks.Count(g => g.verdict == "INVALID_FIXTURE");

        // The preservation of negations is counted by THE OBSERVED occurrences and not by
        // a theoretical vocabulary. The absence of a marker in a source gives "no data".
        var retention = new[] { "not", "no" }.Select(marker =>
        {
            var observed = level0.Sum(s => s.Count(w => string.Equals(w, marker, StringComparison.Ordinal)));
            var inArmA = productLevel1.Sum(s => s.Count(w => string.Equals(w, marker, StringComparison.Ordinal)));
            var inArmB = armBLevel1.Sum(s => s.Count(w => string.Equals(w, marker, StringComparison.Ordinal)));
            return new
            {
                marker,
                observed_occurrences_in_source_words = observed,
                kept_in_arm_a = inArmA,
                kept_in_arm_b = inArmB,
                arm_a_retention = observed == 0 ? (double?)null : inArmA / (double)observed,
                arm_b_retention = observed == 0 ? (double?)null : inArmB / (double)observed,
                human = observed == 0
                    ? "маркера нет в исходных словах: сохранность не измеряется"
                    : "сохранность считается по фактическим вхождениям этого слова",
            };
        }).ToList();

        // The divergence from the product meter: a glued text against files.
        var combined = string.Join("\n", Fixture.Select(f => f.Source));
        var combinedProductLevel1 = SemanticTokenizerPipeline.Level1Tokens(combined);
        var combinedPairs = Math.Max(combinedProductLevel1.Count - 1, 0);
        var fileLocalPairsArmA = productLevel1.Sum(s => Math.Max(s.Count - 1, 0));
        var crossFilePairs = combinedPairs - fileLocalPairsArmA;

        WriteJson($"{resultDir}/before.json", new
        {
            stage = "before-fit",
            human = "потоки слов и проверка эталонов сняты ДО любого обучения",
            product_source_refs = new[]
            {
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:20 Level0Tokens",
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:32 Level1Tokens",
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:118 Stopwords",
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:127 IsStopword",
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:131 Stem",
                "35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs:60 Encode",
                "35.ExperimentsV2/Experiments/E15SemanticTokenizer.cs:27 склейка файлов",
                "12.SemanticCompiler/Prediction/NgramPredictor.cs:103 BigramModelV2.Train",
                "12.SemanticCompiler/Prediction/NgramPredictor.cs:125 BigramModelV2.Predict",
                "12.SemanticCompiler/Prediction/NgramPredictor.cs:167 BigramModelV2.Evaluate",
            },
            fixture = Fixture.Select((f, i) => new
            {
                f.FileId,
                source = f.Source,
                source_words_level0 = level0[i],
                arm_a_words_product_level1 = productLevel1[i],
                arm_a_words_copy_mirror = mirrorLevel1[i],
                arm_b_words_negation_kept = armBLevel1[i],
            }),
            copy_fidelity = new
            {
                arm_a_copy_equals_product_token_for_token = mirrorMismatches.Count == 0,
                mismatch_count = mirrorMismatches.Count,
                mismatches = mirrorMismatches,
                human = mirrorMismatches.Count == 0
                    ? "узкая копия плеча A повторяет продуктовый поток слово в слово; расхождение ноль слов"
                    : "узкая копия плеча A НЕ повторяет продуктовый поток: опыт ничего не доказывает про продукт",
            },
            gold_independent_stem_check = goldChecks,
            invalid_fixture_rows = invalidFixtureRows,
            negation_retention_before_training = retention,
            product_measurer_divergence = new
            {
                combined_text_product_level1_token_count = combinedProductLevel1.Count,
                combined_text_product_level1_words = combinedProductLevel1,
                combined_text_adjacent_pairs = combinedPairs,
                file_local_adjacent_pairs_arm_a = fileLocalPairsArmA,
                cross_file_pairs_created_by_combining = crossFilePairs,
                human = $"продуктовая склейка файлов создаёт {crossFilePairs} перехода через границу файла, которых в коде нет; " +
                        "file-local адаптер этого опыта их не создаёт",
            },
        });

        // ── Stage 2. Two arms: the vocabulary, the cold answer, the training, the answer ──────
        var armA = RunArm("A", "продуктовое поведение без изменений: отрицания удалены списком служебных слов", productLevel1, stateDir);
        var armB = RunArm("B", "единственный фактор: два отрицания not и no освобождены от списка служебных слов", armBLevel1, stateDir);

        WriteJson($"{resultDir}/arms.json", new { stage = "arms", arm_a = armA, arm_b = armB });

        // ── Stage 3. The blind checker of the origin of the transitions ───────────────
        var lineage = BuildLineageControls(armBLevel1);

        // ── Stage 4. The product meter of experiment E15 on the same set ────────
        var e15 = new E15SemanticTokenizer().Run(
            Fixture.Select(f => (Path: f.FileId, Text: f.Source)).ToList(), tier: 1);

        var e15Block = new
        {
            called = "35.ExperimentsV2/Experiments/E15SemanticTokenizer.cs:20 Run",
            is_success = e15.IsSuccess,
            error_message = e15.ErrorMessage,
            baseline_primary = e15.IsSuccess ? e15.Value!.BaselinePrimary : (double?)null,
            enhanced_primary = e15.IsSuccess ? e15.Value!.EnhancedPrimary : (double?)null,
            primary_metric_name = e15.IsSuccess ? e15.Value!.PrimaryMetricName : null,
            human = e15.IsSuccess
                ? "продуктовый измеритель посчитал свою запутанность на этом наборе"
                : "продуктовый измеритель ОТКАЗАЛСЯ считать этот набор; причина записана дословно",
        };

        // ── Stage 5. The threshold of degeneration and the summary numbers ─────────────────────────
        var degeneracy = DegeneracyThreshold.ConstantAnswerer(Exam.Select(t => t.LiteralGold).ToList());

        var exemptionCost = new
        {
            arm_a_vocabulary_size = armA.VocabularySize,
            arm_b_vocabulary_size = armB.VocabularySize,
            vocabulary_growth = armB.VocabularySize - armA.VocabularySize,
            arm_a_lawful_pairs = armA.LawfulPairCount,
            arm_b_lawful_pairs = armB.LawfulPairCount,
            arm_a_perplexity_product_scorer = armA.Perplexity,
            arm_b_perplexity_product_scorer = armB.Perplexity,
            human = "рост словаря и рост числа переходов — это цена сохранения отрицания; " +
                    "сжатие от этого становится слабее, и обе величины показаны рядом",
        };

        WriteJson($"{resultDir}/after.json", new
        {
            stage = "after-fit",
            human = "ответы обычного потребителя после настоящего обучения, контроли и цена",
            arm_a_exam = armA.ExamRows,
            arm_b_exam = armB.ExamRows,
            arm_a_train_controls = armA.TrainControlRows,
            arm_b_train_controls = armB.TrainControlRows,
            lineage_controls = lineage,
            product_measurer_e15 = e15Block,
            degeneracy_threshold = new
            {
                constant_answer = degeneracy.ConstantAnswer,
                hits = degeneracy.Hits,
                total = degeneracy.Total,
                share = degeneracy.Share,
                human = $"постоянный ответчик, всегда отвечающий «{degeneracy.ConstantAnswer}», " +
                        $"берёт {degeneracy.Hits} из {degeneracy.Total} заданий, ничему не учившись; " +
                        "совпадение с этим порогом улучшением не называется",
            },
            exemption_cost = exemptionCost,
        });

        // ── Stage 6. The metrics and the obligatory states ─────────────────────────
        // The checker must accept the honest record and reject both
        // corrupted ones. Any other behaviour is a failure of the obligatory control.
        var lineageAllCorrect = lineage.All(l => l.VerifierAccepted == l.ClaimIsHonest);

        var armALearned = armA.ExamRows.Count(r => r.AnswerSupported && r.MatchesStreamTruth);
        var armBLearned = armB.ExamRows.Count(r => r.AnswerSupported && r.MatchesStreamTruth);

        // The training fitness. The training is considered to have taken place if the cold
        // instance did not answer and after training answers appeared that are derived
        // from the observed transitions, and the positive control is acquired in both
        // arms.
        var positiveControlBothArms =
            armA.ExamRows.Where(r => r.Prefix is "save" or "load").All(r => r.AnswerSupported && r.MatchesStreamTruth) &&
            armB.ExamRows.Where(r => r.Prefix is "save" or "load").All(r => r.AnswerSupported && r.MatchesStreamTruth);

        var coldAllRefused =
            armA.ColdRows.All(r => !r.AnswerSupported) && armB.ColdRows.All(r => !r.AnswerSupported);

        var learningValidity = mirrorMismatches.Count > 0
            ? "INVALID_INCOMPLETE_COMPARISON"
            : !coldAllRefused
                ? "INVALID_UNQUALIFIED_BEFORE"
                : positiveControlBothArms && armA.CountUpdates > 0 && armB.CountUpdates > 0
                    ? "VALID_FOR_NAMED_UNIT"
                    : "INVALID_ZERO_TO_ZERO";

        var hypothesisStatus = learningValidity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : armBLearned > armALearned
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        WriteJson($"{resultDir}/metrics.json", new
        {
            experiment_id = "P120-PRIMARY-01",
            subcase = "P120.1",
            card = "docs/plans/replanning-possible-diffs/experimets/cards/P120-semantic-compression-laws.md",
            learner = "12.SemanticCompiler/Prediction/NgramPredictor.cs BigramModelV2 (счётная память переходов)",
            consumer = "12.SemanticCompiler/Prediction/NgramPredictor.cs:125 BigramModelV2.Predict",
            execution_status = "COMPLETED",
            learning_validity = learningValidity,
            hypothesis_status = hypothesisStatus,
            training_budget = new
            {
                assigned_count_fits_total = 2,
                actual_count_fits_total = 2,
                assigned_files_per_fit = 4,
                actual_files_per_fit = 4,
                assigned_pair_cap_per_arm = 128,
                actual_lawful_pairs_arm_a = armA.LawfulPairCount,
                actual_lawful_pairs_arm_b = armB.LawfulPairCount,
                assigned_predict_budget_total = 20,
                actual_predict_calls_total = _predictCalls,
                presentations_files_per_arm = 4,
                native_count_updates_arm_a = armA.CountUpdates,
                native_count_updates_arm_b = armB.CountUpdates,
                boundary_artifact_updates_arm_a = armA.CountUpdates - armA.LawfulPairCount,
                boundary_artifact_updates_arm_b = armB.CountUpdates - armB.LawfulPairCount,
                neural_forward_passes = 0,
                neural_backward_passes = 0,
                human = "обучаемая часть — счётная память переходов, а не нейронная сеть: " +
                        "прямых и обратных проходов у неё нет, а настоящим обучением является " +
                        "построение счётной таблицы из предъявленных пар",
            },
            before_after = new
            {
                arm_a_cold_answers_supported = armA.ColdRows.Count(r => r.AnswerSupported),
                arm_b_cold_answers_supported = armB.ColdRows.Count(r => r.AnswerSupported),
                arm_a_exam_answered_from_learned_transitions = armALearned,
                arm_b_exam_answered_from_learned_transitions = armBLearned,
                exam_total = Exam.Length,
                arm_a_exam_refusals = armA.ExamRows.Count(r => r.Refusal.Length > 0),
                arm_b_exam_refusals = armB.ExamRows.Count(r => r.Refusal.Length > 0),
                ratio_b_over_a = armALearned == 0 ? (double?)null : armBLearned / (double)armALearned,
                ratio_human = armALearned == 0
                    ? "отношение B к A не определено: в плече A ноль выученных ответов на этой панели"
                    : "отношение считается по числу ответов, выведенных из наблюдённых переходов",
            },
            negation_retention = retention,
            invalid_fixture_rows = invalidFixtureRows,
            lineage_controls_all_as_expected = lineageAllCorrect,
            degeneracy_threshold_share = degeneracy.Share,
            degeneracy_constant_answer = degeneracy.ConstantAnswer,
            exemption_cost = exemptionCost,
            product_measurer_e15_is_success = e15.IsSuccess,
            product_measurer_e15_error = e15.ErrorMessage,
            product_measurer_cross_file_pairs = crossFilePairs,
            copy_fidelity_mismatch_count = mirrorMismatches.Count,
        });

        var mandatoryChecksOk = mirrorMismatches.Count == 0 && lineageAllCorrect && coldAllRefused && positiveControlBothArms;

        WriteJson($"{resultDir}/status.json", new
        {
            experiment_id = "P120-PRIMARY-01",
            execution_status = "COMPLETED",
            learning_validity = learningValidity,
            hypothesis_status = hypothesisStatus,
            mandatory_checks_ok = mandatoryChecksOk,
            mandatory_checks = new
            {
                copy_equals_product = mirrorMismatches.Count == 0,
                lineage_controls_all_as_expected = lineageAllCorrect,
                cold_instance_refused_everything = coldAllRefused,
                positive_control_acquired_in_both_arms = positiveControlBothArms,
                predict_budget_respected = _predictCalls <= 20,
            },
            human = mandatoryChecksOk
                ? "все обязательные проверки опыта зачтены"
                : "обязательная проверка опыта не зачтена: итог не называется успехом",
        });

        return mandatoryChecksOk && _predictCalls <= 20
            ? new RunStatus("COMPLETED", 0, "опыт завершён, обязательные проверки зачтены")
            : new RunStatus("MANDATORY_CHECK_FAILED", 6, "обязательная проверка опыта не зачтена");
    }

    // Find the word that really goes after the prompt in the streams of arm B.
    // Needed for an honest comparison of the literal reference of the card with the rule Stem.
    private static string FindSourceWordFor(ExamTask task,
        List<List<string>> level0, List<List<string>> armBLevel1)
    {
        foreach (var stream in armBLevel1)
            for (var i = 0; i + 1 < stream.Count; i++)
                if (string.Equals(stream[i], task.Prefix, StringComparison.Ordinal))
                    return stream[i + 1];

        // The prompt is not in the stream of arm B: we look for the original word after it in
        // the uncompressed words and run the product rule of cutting the endings.
        foreach (var stream in level0)
            for (var i = 0; i + 1 < stream.Count; i++)
                if (string.Equals(stream[i], task.Prefix, StringComparison.Ordinal))
                    return SemanticTokenizerPipeline.Stem(stream[i + 1]);

        return "нет";
    }

    // One row of the answer of the ordinary consumer.
    internal sealed record AnswerRow(
        string Prefix,
        string LiteralGold,
        string StreamTruth,
        string RawModelAnswer,
        bool AnswerSupported,
        bool MatchesLiteralGold,
        bool MatchesStreamTruth,
        string Refusal,
        string Human);

    internal sealed record ArmResult(
        string Arm,
        string Factor,
        int VocabularySize,
        int LawfulPairCount,
        int CountUpdates,
        int TrainingSequenceLength,
        double Perplexity,
        double Top1,
        int UniqueKeys,
        IReadOnlyList<AnswerRow> ColdRows,
        IReadOnlyList<AnswerRow> ExamRows,
        IReadOnlyList<AnswerRow> TrainControlRows,
        string StatePath);

    // A full pass of one arm: the vocabulary → the cold answer → the training → the answer.
    private static ArmResult RunArm(string arm, string factor,
        List<List<string>> perFileWords, string stateDir)
    {
        // The vocabulary is built by THE PRODUCT encoder over all words of the arm plus
        // one service boundary word. The experiment does not invent its own numbering.
        var flatForVocab = new List<string>();
        for (var i = 0; i < perFileWords.Count; i++)
        {
            flatForVocab.AddRange(perFileWords[i]);
            if (i + 1 < perFileWords.Count) flatForVocab.Add(FileBoundary);
        }
        var (trainingSequence, vocabulary) = SemanticTokenizerPipeline.Encode(flatForVocab);

        // The legitimate transitions are only inside a file. They are recomputed from the streams.
        var lawfulPairs = PairLineageVerifier.RecomputeFileLocalPairs(
            perFileWords.Select(s => (IReadOnlyList<string>)s).ToList());
        var lawfulPairCount = lawfulPairs.Values.Sum();

        var model = new BigramModelV2();

        // BEFORE TRAINING. The cold instance is asked the real tasks.
        var coldRows = Exam.Select(task => Ask(model, vocabulary, lawfulPairs, task, "до обучения")).ToList();

        // THE TRAINING. The product training of the counting table, one pass over
        // the sequence of four files with boundaries between them.
        var trainOp = model.Train(trainingSequence, vocabSizeHint: vocabulary.Count);
        if (!trainOp.IsSuccess)
            throw new InvalidOperationException($"плечо {arm}: продуктовое обучение отказало");

        var countUpdates = Math.Max(trainingSequence.Count - 1, 0);

        // AFTER TRAINING. The same tasks to the same ordinary consumer.
        var examRows = Exam.Select(task => Ask(model, vocabulary, lawfulPairs, task, "после обучения")).ToList();

        // The training control: did the learner acquire its own transitions.
        var trainControlRows = lawfulPairs.Keys
            .OrderBy(k => k, StringComparer.Ordinal)
            .Select(key =>
            {
                var parts = key.Split('\u0001');
                return Ask(model, vocabulary, lawfulPairs,
                    new ExamTask(parts[0], parts[1], "учебный контроль: собственный переход набора"),
                    "учебный контроль");
            })
            .ToList();

        // The product meter of perplexity on the own sequence
        // of the arm is one and the same evaluator for both arms.
        var evalOp = model.Evaluate(trainingSequence);

        // The state of the learner is saved: the counting table and the vocabulary.
        var statePath = $"{stateDir}/arm-{arm}.counts.json";
        WriteJson(statePath, new
        {
            arm,
            factor,
            vocabulary = vocabulary.OrderBy(p => p.Value).Select(p => new { word = p.Key, id = p.Value }),
            vocabulary_size = vocabulary.Count,
            training_sequence_ids = trainingSequence,
            lawful_file_local_transitions = lawfulPairs
                .OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => new
                {
                    previous = p.Key.Split('\u0001')[0],
                    next = p.Key.Split('\u0001')[1],
                    count = p.Value,
                }),
            lawful_transition_total = lawfulPairCount,
            native_count_updates = countUpdates,
            model_vocab_size_after_training = model.VocabSize,
            model_unique_bigram_count_after_training = model.UniqueBigramCount,
        });

        return new ArmResult(
            arm, factor,
            vocabulary.Count,
            lawfulPairCount,
            countUpdates,
            trainingSequence.Count,
            evalOp.IsSuccess ? evalOp.Value!.perplexity : double.NaN,
            evalOp.IsSuccess ? evalOp.Value!.top1 : double.NaN,
            evalOp.IsSuccess ? evalOp.Value!.uniqueKeys : 0,
            coldRows, examRows, trainControlRows, statePath);
    }

    // One question to the ordinary consumer. A refusal is given explicitly, and a substitution
    // of an answer by default is not counted as an explicit answer.
    private static AnswerRow Ask(BigramModelV2 model, Dictionary<string, int> vocabulary,
        Dictionary<string, int> lawfulPairs, ExamTask task, string phase)
    {
        // The truth of the stream: which word really goes after the prompt in this arm.
        var truth = lawfulPairs.Keys
            .Where(k => string.Equals(k.Split('\u0001')[0], task.Prefix, StringComparison.Ordinal))
            .Select(k => k.Split('\u0001')[1])
            .FirstOrDefault() ?? "нет";

        // The word is not in the vocabulary of the arm: this is a refusal by an unknown word and not an answer.
        if (!vocabulary.TryGetValue(task.Prefix, out var prefixId))
            return new AnswerRow(task.Prefix, task.LiteralGold, truth, "нет", false, false, false,
                "ОТКАЗ: слова нет в словаре этого плеча",
                $"{phase}: слово «{task.Prefix}» удалено сжатием и в словарь плеча не попало; это явный отказ, а не ошибка ответа");

        _predictCalls++;
        var predictOp = model.Predict(prefixId);
        if (!predictOp.IsSuccess)
            return new AnswerRow(task.Prefix, task.LiteralGold, truth, "нет", false, false, false,
                "ОТКАЗ: память переходов не обучена",
                $"{phase}: обучаемая память отказала дословно — обученного экземпляра нет");

        var answerId = predictOp.Value;
        var answerWord = vocabulary.FirstOrDefault(p => p.Value == answerId).Key ?? "нет";

        // An answer is considered grounded only if at least one transition was really
        // observed for the prompt in this arm. Otherwise the product
        // Predict returns a word with a zero counter: this is a substitution by
        // default, and it is recorded separately from a real answer.
        var supported = lawfulPairs.Keys.Any(k =>
            string.Equals(k.Split('\u0001')[0], task.Prefix, StringComparison.Ordinal));

        return new AnswerRow(
            task.Prefix, task.LiteralGold, truth, answerWord, supported,
            string.Equals(answerWord, task.LiteralGold, StringComparison.Ordinal),
            string.Equals(answerWord, truth, StringComparison.Ordinal),
            supported ? "" : "ОТКАЗ: у этого слова нет ни одного наблюдённого перехода",
            supported
                ? $"{phase}: обычный потребитель ответил «{answerWord}»; слово потока «{truth}», буквальный эталон карточки «{task.LiteralGold}»"
                : $"{phase}: наблюдённых переходов у слова «{task.Prefix}» нет; «{answerWord}» — подстановка по умолчанию, ответом не считается");
    }

    // The outcome of one control of the origin of the transitions.
    internal sealed record LineageControlRow(
        string Control,
        bool ClaimIsHonest,
        bool VerifierAccepted,
        string VerifierReason,
        int DeclaredTotal,
        int RecomputedTotal,
        string FirstDisagreement,
        string Human);

    // Three records for a blind checker: one honest and two corrupted ones.
    // There is no name of the arm and no name of the corruption in the input record.
    private static List<LineageControlRow> BuildLineageControls(List<List<string>> armBWords)
    {
        var streams = armBWords.Select(s => (IReadOnlyList<string>)s).ToList();
        var honest = PairLineageVerifier.RecomputeFileLocalPairs(streams)
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => new DeclaredTransition(p.Key.Split('\u0001')[0], p.Key.Split('\u0001')[1], p.Value))
            .ToList();

        var results = new List<LineageControlRow>();

        // Control 1 is an honest record. The checker must accept it.
        var v1 = PairLineageVerifier.Verify(new LineageClaim(streams, honest));
        results.Add(new LineageControlRow(
            "честная запись переходов", true, v1.Accepted, v1.Reason,
            v1.DeclaredTotalCount, v1.RecomputedTotalCount, v1.FirstDisagreement,
            v1.Accepted
                ? "честная запись принята: каждый объявленный переход выводится из потоков слов"
                : "честная запись отвергнута: проверяющий неверен"));

        // Control 2: the negation is thrown out, the total number is kept by a replacement with
        // another pair. The checker must reject the loss.
        var substituted = honest
            .Where(t => !string.Equals(t.Previous, "not", StringComparison.Ordinal))
            .Append(new DeclaredTransition("save", "load", 1))
            .ToList();
        var v2 = PairLineageVerifier.Verify(new LineageClaim(streams, substituted));
        results.Add(new LineageControlRow(
            "отрицание выброшено, общее число переходов сохранено подменой пары",
            false, v2.Accepted, v2.Reason,
            v2.DeclaredTotalCount, v2.RecomputedTotalCount, v2.FirstDisagreement,
            v2.Accepted
                ? "порча принята: проверяющий не ловит потерю отрицания при сохранённом числе"
                : "порча отвергнута: совпадения общего числа переходов проверяющему недостаточно"));

        // Control 3: the key and the counter are the same, the answer is replaced. The checker must
        // detect the inconsistency.
        var swapped = honest
            .Select(t => string.Equals(t.Previous, "no", StringComparison.Ordinal)
                ? new DeclaredTransition(t.Previous, "file", t.Count)
                : t)
            .ToList();
        var v3 = PairLineageVerifier.Verify(new LineageClaim(streams, swapped));
        results.Add(new LineageControlRow(
            "ключ и счётчик прежние, подменено слово-ответ",
            false, v3.Accepted, v3.Reason,
            v3.DeclaredTotalCount, v3.RecomputedTotalCount, v3.FirstDisagreement,
            v3.Accepted
                ? "порча принята: проверяющий не ловит подмену ответа при прежнем ключе"
                : "порча отвергнута: подмена слова-ответа при прежнем ключе обнаружена"));

        return results;
    }

    // Writing the evidence: indents, a single line feed, without a byte order
    // mark, without trailing spaces, with a line feed at the end.
    private static void WriteJson(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });

        var lines = json.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n') + "\n";
        File.WriteAllText(path, body, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
