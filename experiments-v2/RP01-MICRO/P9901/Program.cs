// The ninety-ninth experiment: "An unknown token number must not silently disappear".
// Passport P99-PRIMARY-01, queue row Q099 of the single index (line 141).
//
// The trained unit is the table of merges of the word-piece vocabulary. The training
// is performed by the REAL product method through a reference to the project:
//   C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs, method Train, lines 42-80.
// The measured consumer of the trained state is the product assembly back:
//   the same file, method Decode, lines 139-144 (zero bytes for an unknown
//   number stands in line 142).
// The second measured consumer is the product text generator:
//   C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs, the ordinary path
//   lines 75-90 -> GenerateCore 155-251 -> Decode in line 246; the detailed
//   path lines 129-133 with a check of the numbers in lines 188-190 and 230-231.
//
// The link of the training with the measured mechanism is direct and not attached: which
// token number is "unknown" is DETERMINED by the trained vocabulary. Before training
// all numbers are unknown, after training the numbers from the vocabulary size upwards are.
// Training shifts the very boundary of the lawfulness of the stream.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inference;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

namespace P9901Experiment;

public static class Program
{
    // ── Counters of the actual work: they are measured and not estimated ────────
    private static int _trainCalls;
    private static int _encodeCalls;
    private static int _productDecodeCalls;
    private static int _copyDecodeCalls;
    private static int _fixedDecodeCalls;
    private static int _guardedDecodeCalls;
    private static int _ordinaryGenerateCalls;
    private static int _detailedGenerateCalls;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ── Data: the common set "trainable translation memory" ─────────────────
    // The source: 35-P-fixture-packs.md, lines 119-141. The experiment does not change the composition
    // of the set: eight lessons, the source and the translation of each as a separate line.
    private static readonly string[] TrainLines =
    [
        "Anna opened the door",            "Анна открыла дверь",
        "Anna closed the window",          "Анна закрыла окно",
        "Boris opened the window",         "Борис открыл окно",
        "Boris closed the door",           "Борис закрыл дверь",
        "Anna did not open the door",      "Анна не открыла дверь",
        "Anna did not close the window",   "Анна не закрыла окно",
        "Boris did not open the window",   "Борис не открыл окно",
        "Boris did not close the door",    "Борис не закрыл дверь"
    ];

    private static readonly string[] ExamLines =
    [
        "Anna opened the window",          "Анна открыла окно",
        "Anna closed the door",            "Анна закрыла дверь",
        "Boris opened the door",           "Борис открыл дверь",
        "Boris closed the window",         "Борис закрыл окно",
        "Anna did not open the window",    "Анна не открыла окно",
        "Anna did not close the door",     "Анна не закрыла дверь",
        "Boris did not open the door",     "Борис не открыл дверь",
        "Boris did not close the window",  "Борис не закрыл окно"
    ];

    // The constant set of probes for the second, behavioural way of the fingerprint.
    private static readonly string[] FingerprintProbes =
    [
        "Anna opened the door",
        "Борис закрыл дверь",
        "Identifier42"
    ];

    private const int RequestedVocabSize = 2048;   // the requested size of the vocabulary
    private const int TrivialVocabSize = 256;      // the trivial rule: not a single merge
    private const int GeneratorSeedCount = 20;     // random seeds
    private const int GeneratorMaxNewTokens = 8;

    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var outputDirectory = args.Length > 0
            ? args[0]
            : Path.Combine(AppContext.BaseDirectory, "results", "attempt-0001");
        Directory.CreateDirectory(outputDirectory);
        Directory.CreateDirectory(Path.Combine(outputDirectory, "state"));

        var wholeRun = Stopwatch.StartNew();
        var report = new Dictionary<string, object?>();

        try
        {
            Say("Девяносто девятый опыт: неизвестный номер токена не должен молча исчезать.");
            Say("Обучаемая единица — таблица слияний словаря кусочков слов, продуктовый метод обучения.");
            Say("");

            var trainText = string.Join("\n", TrainLines);

            // ── Stage 1. The composition of the data counted before training ───────────
            var composition = MeasureComposition(trainText);
            report["data_composition"] = composition;
            Say($"Состав данных: {composition["train_bytes"]} байт, "
                + $"{composition["distinct_chunks"]} различных кусков, "
                + $"потолок словаря {composition["vocabulary_ceiling"]}.");

            // ── Stage 2. The real zero: there was no training at all ───────────────
            var freshTokenizer = new BpeTokenizer();
            var trueZero = MeasureUntrainedPanel(freshTokenizer);
            report["true_zero_no_training_at_all"] = trueZero;
            Say($"Настоящий ноль (обучения не было): размер словаря {trueZero["vocab_size"]}, "
                + $"признак конца {trueZero["eos_token"]}, "
                + $"точных сборок обратно {trueZero["exact_roundtrip_lines"]} из {ExamLines.Length}, "
                + $"пустых строк {trueZero["empty_result_lines"]} из {ExamLines.Length}.");

            // ── Stage 3. The calibration of the meter BEFORE trusting it ──────
            var calibration = CalibrateFingerprintMeters(trainText);
            report["fingerprint_meter_calibration"] = calibration;
            var meterUsable = (bool)calibration["meter_usable"]!;
            Say($"Калибровка измерителя на эталонах с заведомо известным ответом: "
                + (meterUsable ? "ПРИГОДЕН." : "НЕПРИГОДЕН — его зелёный ответ доказательством не считается."));
            if (!meterUsable)
            {
                throw new InvalidOperationException(
                    "Измеритель отпечатков не прошёл калибровку на эталонах; "
                    + "дальнейшие сравнения состояний недействительны.");
            }

            // ── Stage 4. Real training, two independent arms ────────────
            // The factor of the experiment is the decoder and not the training, so the trained
            // states of the arms MUST match. The independent training of each
            // arm is a free check of the repeatability of training.
            var armA = TrainArm("A", trainText);
            var armB = TrainArm("B", trainText);
            report["arm_A_training"] = armA.Summary;
            report["arm_B_training"] = armB.Summary;
            File.WriteAllText(
                Path.Combine(outputDirectory, "state", "fingerprints-arm-A.json"),
                JsonSerializer.Serialize(armA.Fingerprints, Json), new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(outputDirectory, "state", "fingerprints-arm-B.json"),
                JsonSerializer.Serialize(armB.Fingerprints, Json), new UTF8Encoding(false));

            Say($"Обучение выполнено продуктовым методом. Запрошено {RequestedVocabSize}, "
                + $"фактически получено {armA.Tokenizer.VocabSize}; "
                + $"состояния плеч совпали: {armA.StateHash == armB.StateHash}.");

            // ── Stage 5. Extracting the vocabulary and its calibration ──────────────────
            var vocabularyA = ExtractedVocabulary.FromProductArtifact(armA.Tokenizer);
            var vocabularyB = ExtractedVocabulary.FromProductArtifact(armB.Tokenizer);
            report["extracted_vocabulary_count_arm_A"] = vocabularyA.Count;
            report["extracted_vocabulary_count_arm_B"] = vocabularyB.Count;

            // ── Stage 6. The panel of lawful streams ──────────────────────────────
            var legalPanel = RunLegalPanel(armA.Tokenizer, vocabularyA, armB.Tokenizer, vocabularyB);
            report["panel_legal_streams"] = legalPanel;
            Say($"Законные потоки: токенов всего {legalPanel["total_tokens"]}, "
                + $"точных сборок {legalPanel["exact_roundtrip_lines"]} из {ExamLines.Length}; "
                + $"плечо A и исправление совпали побайтово "
                + $"{legalPanel["fixed_matches_product_bytes_lines"]} из {ExamLines.Length}.");

            // ── Stage 7. The panel of unknown numbers ───────────────────────────
            var unknownPanel = RunUnknownIdPanel(armA.Tokenizer, vocabularyA);
            report["panel_unknown_token_ids"] = unknownPanel;
            var cases = (List<Dictionary<string, object?>>)unknownPanel["cases"]!;
            Say($"Неизвестные номера: случаев {cases.Count}; "
                + $"продукт обнаружил {unknownPanel["detected_by_product"]}, "
                + $"исправление обнаружило {unknownPanel["detected_by_fix"]}; "
                + $"молчаливая потеря неотличима от отсутствия номера в "
                + $"{unknownPanel["silent_loss_indistinguishable"]} случаях из {cases.Count}.");

            // ── Stage 8. The trivial rule and the control assigned by the passport ──
            var trivial = RunTrivialRulePanel(trainText);
            report["trivial_rule_vocab_256"] = trivial;
            Say($"Тривиальное правило (словарь 256, ни одного слияния): "
                + $"точных сборок {trivial["exact_roundtrip_lines"]} из {ExamLines.Length}; "
                + $"номер 256 продуктом обнаружен: {trivial["product_detected_id_256"]}, "
                + $"исправлением обнаружен: {trivial["fix_detected_id_256"]}.");

            // ── Stage 9. The product generator: is the defect reachable ──────────
            var generator = RunGeneratorLeg(armA.Tokenizer);
            report["product_generator_reachability"] = generator;

            // ── Stage 10. The fingerprints after all the work ────────────────────────
            report["arm_A_fingerprints_after_everything"] = CaptureFingerprint(armA.Tokenizer);
            report["state_unchanged_by_reading"] =
                armA.StateHash == armA.Tokenizer.ComputeStateSha256();

            // ── The budget: the assigned and the actual one, separately ────────────────
            report["budget"] = new Dictionary<string, object?>
            {
                ["assigned_by_executor_design"] = new Dictionary<string, object?>
                {
                    ["real_product_training_calls"] = 4,
                    ["note"] = "два плеча опыта, тривиальное правило, и один близнец для калибровки"
                },
                ["actual_measured"] = new Dictionary<string, object?>
                {
                    ["real_product_training_calls"] = _trainCalls,
                    ["encode_calls"] = _encodeCalls,
                    ["product_decode_calls"] = _productDecodeCalls,
                    ["copy_decode_calls"] = _copyDecodeCalls,
                    ["fixed_decode_calls"] = _fixedDecodeCalls,
                    ["guarded_decode_calls"] = _guardedDecodeCalls,
                    ["ordinary_generate_calls"] = _ordinaryGenerateCalls,
                    ["detailed_generate_calls"] = _detailedGenerateCalls
                },
                ["neural_segment_of_the_passport"] = new Dictionary<string, object?>
                {
                    ["executed"] = false,
                    ["kind_of_zero"] = "не исполнялось — настоящий ноль исполнений, а не отсутствие измерения",
                    ["reason"] = "общий обученный старт h64-rms-row/v1 использует словарь "
                        + "\"codec\": \"byte-identity-256\" и продуктовый BpeTokenizer не использует вовсе; "
                        + "живое указание владельца назначило эталоном устройства девяносто восьмой опыт "
                        + "с тем же словарём кусочков слов"
                }
            };

            using var self = Process.GetCurrentProcess();
            report["process_cost"] = new Dictionary<string, object?>
            {
                ["peak_working_set_bytes"] = self.PeakWorkingSet64,
                ["total_processor_seconds"] = Math.Round(self.TotalProcessorTime.TotalSeconds, 3),
                ["note"] = "на весь процесс, включая запуск среды выполнения; "
                    + "как разность между плечами непригодно"
            };

            report["execution_status"] = "COMPLETED";
            report["elapsed_seconds"] = Math.Round(wholeRun.Elapsed.TotalSeconds, 4);

            WriteAll(outputDirectory, report);
            Say("");
            Say($"Прогон завершён за {report["elapsed_seconds"]} секунд. Сырые данные записаны.");
            return 0;
        }
        catch (Exception exception)
        {
            report["execution_status"] = "FAILED";
            report["failure_stage_text"] = exception.ToString();
            report["elapsed_seconds"] = Math.Round(wholeRun.Elapsed.TotalSeconds, 4);
            WriteAll(outputDirectory, report);
            Console.Error.WriteLine(exception.ToString());
            return 3;
        }
    }

    // ── The composition of the data ─────────────────────────────────────────

    private static Dictionary<string, object?> MeasureComposition(string trainText)
    {
        var occurrences = RegexSplitter.Split(trainText).ToList();
        var distinct = occurrences.Distinct(StringComparer.Ordinal).ToList();
        var distinctBytes = distinct.Sum(chunk => Encoding.UTF8.GetByteCount(chunk));
        var examBytes = ExamLines.Sum(line => Encoding.UTF8.GetByteCount(line));
        var examChars = ExamLines.Sum(line => new StringInfo(line).LengthInTextElements);

        return new Dictionary<string, object?>
        {
            ["train_lines"] = TrainLines.Length,
            ["train_bytes"] = Encoding.UTF8.GetByteCount(trainText),
            ["train_chars_with_separators"] = trainText.Length,
            ["train_chars_without_separators"] = TrainLines.Sum(line => line.Length),
            ["chunk_occurrences"] = occurrences.Count,
            ["distinct_chunks"] = distinct.Count,
            ["distinct_chunk_bytes"] = distinctBytes,
            ["vocabulary_ceiling"] = 256 + distinctBytes - distinct.Count,
            ["vocabulary_ceiling_formula"] = "256 + (байт в различных кусках) - (число различных кусков)",
            ["exam_lines"] = ExamLines.Length,
            ["exam_bytes"] = examBytes,
            ["exam_chars"] = examChars,
            ["distinct_chunks_listed"] = distinct
        };
    }

    // ── The real zero ───────────────────────────────────────────────────────

    private static Dictionary<string, object?> MeasureUntrainedPanel(BpeTokenizer fresh)
    {
        var rows = new List<Dictionary<string, object?>>();
        var exact = 0;
        var empty = 0;
        var tokenTotal = 0;

        foreach (var line in ExamLines)
        {
            var ids = Encode(fresh, line);
            var text = Decode(fresh, ids);
            tokenTotal += ids.Count;
            var isExact = string.Equals(text, line, StringComparison.Ordinal);
            if (isExact) exact++;
            if (text.Length == 0) empty++;
            rows.Add(new Dictionary<string, object?>
            {
                ["line"] = line,
                ["encode_token_count"] = ids.Count,
                ["decode_result"] = text,
                ["decode_result_length"] = text.Length,
                ["exact_roundtrip"] = isExact
            });
        }

        return new Dictionary<string, object?>
        {
            ["vocab_size"] = fresh.VocabSize,
            ["eos_token"] = fresh.EosToken,
            ["encode_works"] = tokenTotal > 0,
            ["encode_total_tokens"] = tokenTotal,
            ["exact_roundtrip_lines"] = exact,
            ["empty_result_lines"] = empty,
            ["lines_total"] = ExamLines.Length,
            ["error_signal_present"] = false,
            ["error_signal_note"] = "тип возврата Decode — string; ни исключения, ни кода ошибки нет",
            ["rows"] = rows
        };
    }

    // ── The calibration of both ways of the fingerprint ─────────────────────

    private static Dictionary<string, object?> CalibrateFingerprintMeters(string trainText)
    {
        var twinOne = new BpeTokenizer();
        Train(twinOne, trainText, RequestedVocabSize);
        var twinTwo = new BpeTokenizer();
        Train(twinTwo, trainText, RequestedVocabSize);

        var otherText = string.Join("\n", ExamLines);
        var onOtherText = new BpeTokenizer();
        Train(onOtherText, otherText, RequestedVocabSize);

        var fresh = new BpeTokenizer();

        var references = new List<Dictionary<string, object?>>
        {
            CalibrationRow("два словаря на одном тексте", "одинаково", true, twinOne, twinTwo),
            CalibrationRow("словарь на учебном тексте против словаря на экзаменационном",
                "различно", false, twinOne, onOtherText),
            CalibrationRow("свежий словарь против обученного", "различно", false, fresh, twinOne)
        };

        var usable = references.All(row => (bool)row["serialization_method_correct"]!
                                           && (bool)row["behavioural_method_correct"]!);

        return new Dictionary<string, object?>
        {
            ["why_two_methods"] = "открытый отпечаток и открытая запись состояния идут через одну "
                + "внутреннюю сериализацию (строки 556-576), поэтому одна неверная идиома в двух "
                + "местах сделала бы собственную проверку ложно зелёной; второй способ сериализацию "
                + "не использует вовсе",
            ["method_1"] = "отпечаток канонической сериализации, ComputeStateSha256, строки 176-179",
            ["method_2"] = "поведенческий: последовательности токенов на постоянном наборе проб "
                + "плюс прямое чтение размера словаря",
            ["references"] = references,
            ["meter_usable"] = usable
        };
    }

    private static Dictionary<string, object?> CalibrationRow(
        string name, string expectedWord, bool expectedSame, BpeTokenizer left, BpeTokenizer right)
    {
        var serializationSame = left.ComputeStateSha256() == right.ComputeStateSha256();
        var behaviouralSame = BehaviouralFingerprint(left) == BehaviouralFingerprint(right);
        return new Dictionary<string, object?>
        {
            ["reference"] = name,
            ["known_answer"] = expectedWord,
            ["serialization_method_said"] = serializationSame ? "одинаково" : "различно",
            ["behavioural_method_said"] = behaviouralSame ? "одинаково" : "различно",
            ["serialization_method_correct"] = serializationSame == expectedSame,
            ["behavioural_method_correct"] = behaviouralSame == expectedSame
        };
    }

    private static string BehaviouralFingerprint(BpeTokenizer tokenizer)
    {
        // Does not use the serialization: only the vocabulary size and the observed
        // behaviour of the parsing on a constant set of probes.
        var builder = new StringBuilder();
        builder.Append("vocab=").Append(tokenizer.VocabSize).Append(';');
        foreach (var probe in FingerprintProbes)
        {
            builder.Append(string.Join(",", Encode(tokenizer, probe))).Append(';');
        }
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant()[..12];
    }

    private static Dictionary<string, object?> CaptureFingerprint(BpeTokenizer tokenizer) =>
        new()
        {
            ["serialization"] = tokenizer.ComputeStateSha256()[..12],
            ["behavioural"] = BehaviouralFingerprint(tokenizer)
        };

    // ── The training of one arm with fingerprints at five points ────────────

    private sealed class Arm
    {
        public required string Name { get; init; }
        public required BpeTokenizer Tokenizer { get; init; }
        public required string StateHash { get; init; }
        public required Dictionary<string, object?> Fingerprints { get; init; }
        public required Dictionary<string, object?> Summary { get; init; }
    }

    private static Arm TrainArm(string name, string trainText)
    {
        var tokenizer = new BpeTokenizer();
        var points = new List<Dictionary<string, object?>>
        {
            Point("1 — до обучения", tokenizer)
        };

        var trainWatch = Stopwatch.StartNew();
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        Train(tokenizer, trainText, RequestedVocabSize);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        trainWatch.Stop();
        points.Add(Point("2 — после обучения", tokenizer));

        foreach (var line in ExamLines) Encode(tokenizer, line);
        points.Add(Point("3 — после 16 разборов", tokenizer));

        foreach (var line in ExamLines) Decode(tokenizer, Encode(tokenizer, line));
        points.Add(Point("4 — после 16 законных сборок обратно", tokenizer));

        var unknown = tokenizer.VocabSize;
        for (var i = 0; i < 8; i++) Decode(tokenizer, [unknown + i]);
        points.Add(Point("5 — после 8 сборок с неизвестным номером", tokenizer));

        var transitions = new List<Dictionary<string, object?>>();
        for (var i = 1; i < points.Count; i++)
        {
            transitions.Add(new Dictionary<string, object?>
            {
                ["transition"] = $"{points[i - 1]["point"]} -> {points[i]["point"]}",
                ["serialization_method"] =
                    (string?)points[i - 1]["serialization"] == (string?)points[i]["serialization"]
                        ? "не изменилось" : "изменилось",
                ["behavioural_method"] =
                    (string?)points[i - 1]["behavioural"] == (string?)points[i]["behavioural"]
                        ? "не изменилось" : "изменилось",
                ["both_methods_agree"] =
                    ((string?)points[i - 1]["serialization"] == (string?)points[i]["serialization"])
                    == ((string?)points[i - 1]["behavioural"] == (string?)points[i]["behavioural"])
            });
        }

        return new Arm
        {
            Name = name,
            Tokenizer = tokenizer,
            StateHash = tokenizer.ComputeStateSha256(),
            Fingerprints = new Dictionary<string, object?>
            {
                ["arm"] = name,
                ["points"] = points,
                ["transitions"] = transitions
            },
            Summary = new Dictionary<string, object?>
            {
                ["arm"] = name,
                ["learned_unit"] = "таблица слияний словаря кусочков слов",
                ["product_training_method"] = "01.Tokenizer/BpeTokenizer.cs::Train, строки 42-80",
                ["requested_vocab_size"] = RequestedVocabSize,
                ["actual_vocab_size"] = tokenizer.VocabSize,
                ["learned_merges"] = tokenizer.VocabSize - 256,
                ["requested_size_reached"] = tokenizer.VocabSize == RequestedVocabSize,
                ["loop_exit_reason"] = tokenizer.VocabSize == RequestedVocabSize
                    ? "достигнут запрошенный размер"
                    : "исчерпание соседних пар, строка 72 — без всякого признака наружу",
                ["eos_token"] = tokenizer.EosToken,
                ["training_seconds"] = Math.Round(trainWatch.Elapsed.TotalSeconds, 6),
                ["training_allocated_bytes"] = allocated,
                ["state_sha256"] = tokenizer.ComputeStateSha256(),
                ["neural_updates"] = 0,
                ["neural_updates_note"] = "у словаря кусочков слов нейронных обновлений нет по устройству",
                ["model_layers_total_or_not_applicable"] = "не применяется",
                ["unit_flow_levels_or_not_applicable"] = "не применяется"
            }
        };
    }

    private static Dictionary<string, object?> Point(string label, BpeTokenizer tokenizer) =>
        new()
        {
            ["point"] = label,
            ["vocab_size"] = tokenizer.VocabSize,
            ["serialization"] = tokenizer.ComputeStateSha256()[..12],
            ["behavioural"] = BehaviouralFingerprint(tokenizer)
        };

    // ── The panel of lawful streams ─────────────────────────────────────────

    private static Dictionary<string, object?> RunLegalPanel(
        BpeTokenizer tokenizerA, ExtractedVocabulary vocabularyA,
        BpeTokenizer tokenizerB, ExtractedVocabulary vocabularyB)
    {
        var rows = new List<Dictionary<string, object?>>();
        var exact = 0;
        var copyMatchesProduct = 0;
        var fixedMatchesProductText = 0;
        var fixedMatchesProductBytes = 0;
        var guardedMatchesProduct = 0;
        var totalTokens = 0;
        var perLineTokens = new List<int>();

        foreach (var line in ExamLines)
        {
            var ids = Encode(tokenizerA, line);
            totalTokens += ids.Count;
            perLineTokens.Add(ids.Count);

            var product = Decode(tokenizerA, ids);                                  // arm A
            var copy = CopyDecode(vocabularyA, ids);                                 // calibration
            var repaired = FixedDecode(vocabularyB, ids);                            // arm B
            var guarded = GuardedDecode(tokenizerB, vocabularyB, ids);               // arm B, the guard

            var productBytes = Encoding.UTF8.GetBytes(product);
            var isExact = string.Equals(product, line, StringComparison.Ordinal);
            var copySame = string.Equals(copy.Text, product, StringComparison.Ordinal);
            var fixedSameText = repaired.Accepted
                && string.Equals(repaired.Text, product, StringComparison.Ordinal);
            var fixedSameBytes = repaired.Accepted && productBytes.SequenceEqual(repaired.Bytes);
            var guardedSame = guarded.Accepted
                && string.Equals(guarded.Text, product, StringComparison.Ordinal);

            if (isExact) exact++;
            if (copySame) copyMatchesProduct++;
            if (fixedSameText) fixedMatchesProductText++;
            if (fixedSameBytes) fixedMatchesProductBytes++;
            if (guardedSame) guardedMatchesProduct++;

            rows.Add(new Dictionary<string, object?>
            {
                ["line"] = line,
                ["token_count"] = ids.Count,
                ["token_ids"] = ids,
                ["product_result"] = product,
                ["exact_roundtrip"] = isExact,
                ["copy_matches_product"] = copySame,
                ["fix_accepted"] = repaired.Accepted,
                ["fix_matches_product_text"] = fixedSameText,
                ["fix_matches_product_bytes"] = fixedSameBytes,
                ["guarded_matches_product"] = guardedSame
            });
        }

        return new Dictionary<string, object?>
        {
            ["what_this_panel_proves"] = "исправление не ломает законные случаи: на обученном "
                + "словаре сборка обратно остаётся побайтово той же",
            ["lines_total"] = ExamLines.Length,
            ["total_tokens"] = totalTokens,
            ["per_line_tokens"] = perLineTokens,
            ["exact_roundtrip_lines"] = exact,
            ["exact_roundtrip_degeneracy_threshold"] = ExamLines.Length,
            ["exact_roundtrip_trivial_rule_result"] = ExamLines.Length,
            ["exact_roundtrip_no_training_at_all_result"] = 0,
            ["exact_roundtrip_metric_is_degenerate"] = true,
            ["exact_roundtrip_degeneracy_note"] = "тривиальное правило (словарь 256 без слияний) "
                + "даёт столько же точных сборок, сколько обученный словарь, поэтому показатель "
                + "об обучении не говорит ничего",
            ["copy_matches_product_lines"] = copyMatchesProduct,
            ["fix_matches_product_text_lines"] = fixedMatchesProductText,
            ["fixed_matches_product_bytes_lines"] = fixedMatchesProductBytes,
            ["guarded_matches_product_lines"] = guardedMatchesProduct,
            ["guarded_byte_identity_is_by_construction_not_measured"] = true,
            ["rows"] = rows
        };
    }

    // ── The panel of unknown numbers ────────────────────────────────────────

    private static Dictionary<string, object?> RunUnknownIdPanel(
        BpeTokenizer tokenizer, ExtractedVocabulary vocabulary)
    {
        var vocabSize = tokenizer.VocabSize;
        var streams = ExamLines.Select(line => Encode(tokenizer, line)).ToList();

        var definitions = new List<(string Name, List<int> Stream, int InsertedAt)>
        {
            ("неизвестный номер в середине", Insert(streams[0], 1, vocabSize), 1),
            ("неизвестный номер в начале", Insert(streams[1], 0, vocabSize), 0),
            ("неизвестный номер в конце", Insert(streams[2], streams[2].Count, vocabSize), streams[2].Count),
            ("отрицательный номер", Insert(streams[3], 1, -1), 1),
            ("наибольшее целое как номер", Insert(streams[4], 1, int.MaxValue), 1),
            ("заведомо большой номер 100000", Insert(streams[5], 1, 100000), 1),
            ("два неизвестных номера", Insert(Insert(streams[6], 1, vocabSize), 3, vocabSize + 5), 1),
            ("поток только из неизвестных номеров",
                [vocabSize, vocabSize + 1, vocabSize + 2], 0)
        };

        var cases = new List<Dictionary<string, object?>>();
        var detectedByProduct = 0;
        var detectedByFix = 0;
        var indistinguishable = 0;
        var copyAgreed = 0;

        foreach (var (name, stream, insertedAt) in definitions)
        {
            var withoutUnknown = stream.Where(id => vocabulary.TryGet(id, out _)).ToList();

            var product = Decode(tokenizer, stream);
            var productWithoutUnknown = Decode(tokenizer, withoutUnknown);
            var copy = CopyDecode(vocabulary, stream);
            var repaired = FixedDecode(vocabulary, stream);

            // The main measurement: can the result of the product be distinguished from the result
            // of the same stream from which the unknown numbers are simply thrown out.
            var same = string.Equals(product, productWithoutUnknown, StringComparison.Ordinal);
            if (same) indistinguishable++;
            if (!repaired.Accepted) detectedByFix++;
            if (string.Equals(copy.Text, product, StringComparison.Ordinal)) copyAgreed++;

            var productBytes = Encoding.UTF8.GetBytes(product);
            var validUtf8 = copy.Bytes.SequenceEqual(productBytes);

            cases.Add(new Dictionary<string, object?>
            {
                ["case"] = name,
                ["stream"] = stream,
                ["unknown_ids_in_stream"] = stream.Where(id => !vocabulary.TryGet(id, out _)).ToList(),
                ["inserted_at_position"] = insertedAt,
                ["product_result"] = product,
                ["product_result_of_same_stream_without_unknown_ids"] = productWithoutUnknown,
                ["product_results_are_indistinguishable"] = same,
                ["product_reported_error"] = false,
                ["product_detected_unknown_id"] = false,
                ["copy_agrees_with_product"] = string.Equals(copy.Text, product, StringComparison.Ordinal),
                ["remaining_bytes_are_valid_utf8"] = validUtf8,
                ["fix_accepted"] = repaired.Accepted,
                ["fix_error_code"] = repaired.ErrorCode,
                ["fix_failed_position"] = repaired.FailedPosition,
                ["fix_failed_token_id"] = repaired.FailedTokenId,
                ["fix_published_bytes"] = repaired.Bytes.Length
            });
        }

        return new Dictionary<string, object?>
        {
            ["vocab_size_at_measurement"] = vocabSize,
            ["unknown_means"] = "номер, которого нет в обученном словаре; до обучения такими были ВСЕ номера",
            ["cases_total"] = definitions.Count,
            ["detected_by_product"] = detectedByProduct,
            ["detected_by_fix"] = detectedByFix,
            ["detection_degeneracy_threshold"] = definitions.Count,
            ["detection_trivial_rule_result"] = definitions.Count,
            ["detection_trivial_rule_note"] = "обнаружитель, который отказывает всегда и всем, "
                + "получит столько же, сколько правильное исправление",
            ["detection_metric_is_degenerate_alone"] = true,
            ["detection_metric_valid_only_paired_with"] = "panel_legal_streams."
                + "fixed_matches_product_bytes_lines должно равняться числу законных строк",
            ["silent_loss_indistinguishable"] = indistinguishable,
            ["copy_agreed_with_product_cases"] = copyAgreed,
            ["cases"] = cases
        };
    }

    private static List<int> Insert(List<int> source, int position, int value)
    {
        var copy = new List<int>(source);
        copy.Insert(position, value);
        return copy;
    }

    // ── The trivial rule and the control of number 256 assigned by the passport ──

    private static Dictionary<string, object?> RunTrivialRulePanel(string trainText)
    {
        var trivial = new BpeTokenizer();
        Train(trivial, trainText, TrivialVocabSize);
        var vocabulary = ExtractedVocabulary.FromProductArtifact(trivial);

        var exact = 0;
        var totalTokens = 0;
        foreach (var line in ExamLines)
        {
            var ids = Encode(trivial, line);
            totalTokens += ids.Count;
            if (string.Equals(Decode(trivial, ids), line, StringComparison.Ordinal)) exact++;
        }

        // The control of the passport: the vocabulary is exactly 256, the number 256 is appended to the stream.
        var baseStream = Encode(trivial, ExamLines[0]);
        var withAppended = new List<int>(baseStream) { 256 };
        var productBase = Decode(trivial, baseStream);
        var productAppended = Decode(trivial, withAppended);
        var repaired = FixedDecode(vocabulary, withAppended);

        return new Dictionary<string, object?>
        {
            ["requested_vocab_size"] = TrivialVocabSize,
            ["actual_vocab_size"] = trivial.VocabSize,
            ["learned_merges"] = trivial.VocabSize - 256,
            ["exam_total_tokens"] = totalTokens,
            ["exact_roundtrip_lines"] = exact,
            ["lines_total"] = ExamLines.Length,
            ["passport_control_id_256"] = new Dictionary<string, object?>
            {
                ["without_appended_256"] = productBase,
                ["with_appended_256"] = productAppended,
                ["results_identical"] = string.Equals(productBase, productAppended, StringComparison.Ordinal),
                ["product_detected_id_256"] = false,
                ["fix_detected_id_256"] = !repaired.Accepted,
                ["fix_failed_position"] = repaired.FailedPosition,
                ["fix_failed_token_id"] = repaired.FailedTokenId
            },
            ["product_detected_id_256"] = false,
            ["fix_detected_id_256"] = !repaired.Accepted
        };
    }

    // ── The product generator: is the defect reachable by the ordinary path ─────

    private static Dictionary<string, object?> RunGeneratorLeg(BpeTokenizer tokenizer)
    {
        var actualVocabSize = tokenizer.VocabSize;
        const string prompt = "Anna opened the";
        var eos = tokenizer.EosToken;

        var configurations = new List<Dictionary<string, object?>>
        {
            RunGeneratorConfiguration(
                "вызывающий поверил запрошенному размеру словаря",
                RequestedVocabSize, tokenizer, prompt, eos),
            RunGeneratorConfiguration(
                "вызывающий прочитал фактический размер словаря",
                actualVocabSize, tokenizer, prompt, eos)
        };

        return new Dictionary<string, object?>
        {
            ["what_this_leg_proves"] = "дефект достижим обычным продуктовым путём генерации, "
                + "а не только прямым вызовом библиотеки; неизвестный номер возникает "
                + "естественно из разрыва между запрошенным и фактическим размером словаря",
            ["model_is_not_trained"] = true,
            ["model_role"] = "контролируемый источник номеров токенов для настоящего продуктового "
                + "генератора; обучаемая единица опыта — таблица слияний словаря, не эта модель",
            ["ordinary_path"] = "09.Inference/TextGenerator.cs строки 75-90, проверок номеров нет",
            ["detailed_path"] = "09.Inference/TextGenerator.cs строки 129-133, проверки в строках 188-190 и 230-231",
            ["actual_vocab_size"] = actualVocabSize,
            ["prompt"] = prompt,
            ["eos_token_passed_to_both_paths"] = eos,
            ["max_new_tokens"] = GeneratorMaxNewTokens,
            ["seeds"] = GeneratorSeedCount,
            ["configurations"] = configurations
        };
    }

    private static Dictionary<string, object?> RunGeneratorConfiguration(
        string name, int modelVocabSize, BpeTokenizer tokenizer, string prompt, int eos)
    {
        var configuration = new ModelConfig
        {
            VocabSize = modelVocabSize,
            ContextLen = 64,
            HiddenDim = 64,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 176
        };

        var rows = new List<Dictionary<string, object?>>();
        var silentlyAnswered = 0;
        var detailedRefused = 0;
        var bothAnsweredIdentically = 0;
        var ordinaryEmptyAnswers = 0;
        string? buildError = null;

        try
        {
            var model = new LlmModel(configuration);
            var generator = new TextGenerator(model, tokenizer);

            for (var seed = 1; seed <= GeneratorSeedCount; seed++)
            {
                string? ordinaryText = null;
                string? ordinaryError = null;
                try
                {
                    _ordinaryGenerateCalls++;
                    ordinaryText = generator.Generate(
                        prompt, GeneratorMaxNewTokens, 1.0f, 0, 1.0f, seed, CancellationToken.None);
                }
                catch (Exception exception)
                {
                    ordinaryError = exception.Message;
                }

                string? detailedText = null;
                string? detailedError = null;
                try
                {
                    _detailedGenerateCalls++;
                    detailedText = generator.GenerateDetailed(
                        prompt, GeneratorMaxNewTokens, 1.0f, 0, 1.0f, seed, eos,
                        CancellationToken.None).Text;
                }
                catch (Exception exception)
                {
                    detailedError = exception.Message;
                }

                var ordinaryAnswered = ordinaryError is null;
                var detailedRefusedHere = detailedError is not null;
                if (ordinaryAnswered && detailedRefusedHere) silentlyAnswered++;
                if (detailedRefusedHere) detailedRefused++;
                if (ordinaryAnswered && !detailedRefusedHere
                    && string.Equals(ordinaryText, detailedText, StringComparison.Ordinal))
                {
                    bothAnsweredIdentically++;
                }
                if (ordinaryAnswered && ordinaryText!.Length == 0) ordinaryEmptyAnswers++;

                rows.Add(new Dictionary<string, object?>
                {
                    ["seed"] = seed,
                    ["ordinary_answered"] = ordinaryAnswered,
                    ["ordinary_text"] = ordinaryText,
                    ["ordinary_text_bytes"] = ordinaryText is null
                        ? 0 : Encoding.UTF8.GetByteCount(ordinaryText),
                    ["ordinary_error"] = ordinaryError,
                    ["detailed_refused"] = detailedRefusedHere,
                    ["detailed_error"] = detailedError,
                    ["detailed_text"] = detailedText,
                    ["texts_identical"] = ordinaryAnswered && !detailedRefusedHere
                        && string.Equals(ordinaryText, detailedText, StringComparison.Ordinal)
                });
            }
        }
        catch (Exception exception)
        {
            buildError = exception.ToString();
        }

        return new Dictionary<string, object?>
        {
            ["configuration"] = name,
            ["model_vocab_size"] = modelVocabSize,
            ["tokenizer_vocab_size"] = tokenizer.VocabSize,
            ["unknown_id_share_of_model_range"] = modelVocabSize > tokenizer.VocabSize
                ? Math.Round((modelVocabSize - (double)tokenizer.VocabSize) / modelVocabSize, 4)
                : 0d,
            ["seeds_total"] = GeneratorSeedCount,
            ["ordinary_answered_while_detailed_refused"] = silentlyAnswered,
            ["detailed_refused_seeds"] = detailedRefused,
            ["both_answered_and_texts_identical"] = bothAnsweredIdentically,
            ["ordinary_returned_empty_answer"] = ordinaryEmptyAnswers,
            ["model_build_error"] = buildError,
            ["rows"] = rows
        };
    }

    // ── Wrappers with counters: product calls are counted and not estimated ─

    private static void Train(BpeTokenizer tokenizer, string text, int vocabSize)
    {
        _trainCalls++;
        tokenizer.Train(text, vocabSize);
    }

    private static List<int> Encode(BpeTokenizer tokenizer, string text)
    {
        _encodeCalls++;
        return tokenizer.Encode(text);
    }

    private static string Decode(BpeTokenizer tokenizer, List<int> ids)
    {
        _productDecodeCalls++;
        return tokenizer.Decode(ids);
    }

    private static DecodeOutcome CopyDecode(ExtractedVocabulary vocabulary, List<int> ids)
    {
        _copyDecodeCalls++;
        return StrictDecode.CopyOfProductDecode(vocabulary, ids);
    }

    private static DecodeOutcome FixedDecode(ExtractedVocabulary vocabulary, List<int> ids)
    {
        _fixedDecodeCalls++;
        return StrictDecode.FixedDecode(vocabulary, ids);
    }

    private static DecodeOutcome GuardedDecode(
        BpeTokenizer tokenizer, ExtractedVocabulary vocabulary, List<int> ids)
    {
        _guardedDecodeCalls++;
        return StrictDecode.GuardedProductDecode(tokenizer, vocabulary, ids);
    }

    // ── Writing the raw data ────────────────────────────────────────────────

    private static void WriteAll(string directory, Dictionary<string, object?> report)
    {
        Write(directory, "before.json", new Dictionary<string, object?>
        {
            ["data_composition"] = report.GetValueOrDefault("data_composition"),
            ["true_zero_no_training_at_all"] = report.GetValueOrDefault("true_zero_no_training_at_all"),
            ["fingerprint_meter_calibration"] = report.GetValueOrDefault("fingerprint_meter_calibration")
        });

        Write(directory, "arms.json", new Dictionary<string, object?>
        {
            ["arm_A_training"] = report.GetValueOrDefault("arm_A_training"),
            ["arm_B_training"] = report.GetValueOrDefault("arm_B_training"),
            ["extracted_vocabulary_count_arm_A"] = report.GetValueOrDefault("extracted_vocabulary_count_arm_A"),
            ["extracted_vocabulary_count_arm_B"] = report.GetValueOrDefault("extracted_vocabulary_count_arm_B"),
            ["panel_legal_streams"] = report.GetValueOrDefault("panel_legal_streams"),
            ["panel_unknown_token_ids"] = report.GetValueOrDefault("panel_unknown_token_ids")
        });

        Write(directory, "after.json", new Dictionary<string, object?>
        {
            ["trivial_rule_vocab_256"] = report.GetValueOrDefault("trivial_rule_vocab_256"),
            ["product_generator_reachability"] = report.GetValueOrDefault("product_generator_reachability"),
            ["arm_A_fingerprints_after_everything"] =
                report.GetValueOrDefault("arm_A_fingerprints_after_everything"),
            ["state_unchanged_by_reading"] = report.GetValueOrDefault("state_unchanged_by_reading")
        });

        Write(directory, "metrics.json", report);

        Write(directory, "status.json", new Dictionary<string, object?>
        {
            ["experiment"] = "P99-PRIMARY-01",
            ["queue_row"] = "Q099",
            ["execution_status"] = report.GetValueOrDefault("execution_status"),
            ["learned_unit"] = "таблица слияний словаря кусочков слов, "
                + "01.Tokenizer/BpeTokenizer.cs::Train строки 42-80",
            ["measured_consumer"] = "01.Tokenizer/BpeTokenizer.cs::Decode строки 139-144 "
                + "и 09.Inference/TextGenerator.cs обычный против подробного пути",
            ["one_factor"] = "сборка обратно без проверки номера против сборки обратно с проверкой",
            ["neural_segment_executed"] = false,
            ["budget"] = report.GetValueOrDefault("budget"),
            ["elapsed_seconds"] = report.GetValueOrDefault("elapsed_seconds"),
            ["failure_stage_text"] = report.GetValueOrDefault("failure_stage_text")
        });
    }

    private static void Write(string directory, string name, object payload) =>
        File.WriteAllText(
            Path.Combine(directory, name),
            JsonSerializer.Serialize(payload, Json),
            new UTF8Encoding(false));

    private static void Say(string line) => Console.WriteLine(line);
}
