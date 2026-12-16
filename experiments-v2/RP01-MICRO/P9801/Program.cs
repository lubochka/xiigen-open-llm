// The host of the ninety-eighth experiment: "The capacity of the word-piece vocabulary and the price
// of parsing text" (passport P98-PRIMARY-01, subcase P98.1, check profile
// D04, translation from English into Russian).
//
// What happens here in human terms. We take one and the same training text of
// eight translation lessons. Twice we honestly train the word-piece vocabulary by the native
// product method: once we ask for a vocabulary of 629 tokens, the second time for
// 2048. This is the only differing factor. Then by the same
// twenty lines (sixteen examination ones and four control ones)
// we check into how many tokens the text is parsed, how many of them stayed
// a single-byte fallback, and whether the text is assembled back byte for byte exactly.
//
// Separately and most important: we prove by fingerprints that training the vocabulary is
// real training (the state changes), while parsing text into tokens is NOT
// training (the state does not change). For this the fingerprint of the state is taken
// at four points of every arm and by TWO independent ways, and the ways
// themselves are calibrated on references with an answer known in advance.
//
// Next to every number of correctness the threshold of degeneration and the result
// of a trivial rule without any training are written, as separate fields and not as words in
// prose.
//
// The product code does not change. The measured logic is attached by a reference to the project
// 01.Tokenizer. Only the sequence of the parsing calls is carried over as a copy,
// so that the price can be counted; its honesty is proven by the match
// of its output with the real product parsing.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Tokenizer;

namespace P9801Experiment;

public static class Program
{
    // ── The data assigned by the passport ───────────────────────────────────

    // Eight translation lessons of the common set "trainable translation memory"
    // (35-P-fixture-packs.md, lines 121-129). The order of the lines of the training text
    // is set by the passport: the source of the first lesson, the translation of the first lesson, and so
    // on until the eighth; the separator is a line feed.
    private static readonly (string Source, string Target)[] TrainLessons =
    {
        ("Anna opened the door",          "Анна открыла дверь"),
        ("Anna closed the window",        "Анна закрыла окно"),
        ("Boris opened the window",       "Борис открыл окно"),
        ("Boris closed the door",         "Борис закрыл дверь"),
        ("Anna did not open the door",    "Анна не открыла дверь"),
        ("Anna did not close the window", "Анна не закрыла окно"),
        ("Boris did not open the window", "Борис не открыл окно"),
        ("Boris did not close the door",  "Борис не закрыл дверь")
    };

    // Eight examination lessons of the same set (lines 132-139).
    private static readonly (string Source, string Target)[] ExamLessons =
    {
        ("Anna opened the window",        "Анна открыла окно"),
        ("Anna closed the door",          "Анна закрыла дверь"),
        ("Boris opened the door",         "Борис открыл дверь"),
        ("Boris closed the window",       "Борис закрыл окно"),
        ("Anna did not open the window",  "Анна не открыла окно"),
        ("Anna did not close the door",   "Анна не закрыла дверь"),
        ("Boris did not open the door",   "Борис не открыл дверь"),
        ("Boris did not close the window","Борис не закрыл окно")
    };

    // Four control lines, verbatim from the passport (line 10). The last one is
    // the Russian letter «е» (U+0435) plus a separate stress mark (U+0301).
    private static readonly string[] Controls =
    {
        "Identifier42",
        "Борис",
        "\U0001F600",
        "е́"
    };

    // The requested sizes of the vocabulary: the only differing factor of the experiment.
    private const int RequestedVocabArmA = 629;
    private const int RequestedVocabArmB = 2048;

    // The size of the attention window into which the passport asks to fit the translations.
    private const int ContextWindowTokens = 2048;

    // The constant set of probes for the second, independent way of the fingerprint.
    private static readonly string[] FingerprintProbes = { "Anna", " дверь", "е́" };

    // ── Counters of the actual budget ───────────────────────────────────────
    // The budget is not estimated but measured: every product call is counted.

    private static long _budgetedTrain, _budgetedEncode, _budgetedDecode;
    private static long _extraTrain, _extraEncode, _extraDecode;

    private static void TrainBudgeted(BpeTokenizer t, string text, int size)
    {
        _budgetedTrain++;
        t.Train(text, size);
    }

    private static void TrainExtra(BpeTokenizer t, string text, int size)
    {
        _extraTrain++;
        t.Train(text, size);
    }

    private static List<int> EncodeBudgeted(BpeTokenizer t, string s)
    {
        _budgetedEncode++;
        return t.Encode(s);
    }

    private static List<int> EncodeExtra(BpeTokenizer t, string s)
    {
        _extraEncode++;
        return t.Encode(s);
    }

    private static string DecodeBudgeted(BpeTokenizer t, List<int> ids)
    {
        _budgetedDecode++;
        return t.Decode(ids);
    }

    private static string DecodeExtra(BpeTokenizer t, List<int> ids)
    {
        _extraDecode++;
        return t.Decode(ids);
    }

    // ── The entry point ──────────────────────────────────────────────────────────

    public static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Нужен один аргумент: каталог результатов.");
            return 2;
        }

        string resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);
        Directory.CreateDirectory(Path.Combine(resultRoot, "state"));

        string trainText = BuildTrainText();
        string[] examStrings = BuildExamStrings();
        string[] panel = examStrings.Concat(Controls).ToArray();   // 16 + 4 = 20

        var wholeRun = Stopwatch.StartNew();

        // ── Stage 1. The inventory of the data composition counted by the PRODUCT splitter.
        // This is an independent check of my prediction of the capacity ceiling: the ceiling
        // is derived from the number of different pieces and their total length.
        var dataInventory = BuildDataInventory(trainText, examStrings);

        // ── Stage 2. The check of the meter itself on references with a known answer.
        var instrument = CalibrateFingerprintInstrument(trainText);

        // ── Stage 3. The real zero: an instance on which training was NOT performed.
        var coldObservation = ObserveColdInstance(panel);

        // ── Stage 4. The trivial rule: training was called but learned nothing.
        var trivialRule = RunZeroLearningBaseline(trainText, panel);

        // ── Stage 5. The two arms of the passport.
        var armA = RunArm("A", RequestedVocabArmA, trainText, panel, resultRoot);
        var armB = RunArm("B", RequestedVocabArmB, trainText, panel, resultRoot);

        // ── Stage 6. The correction of the found price defect and the repeated measurement.
        var repairA = RunRepair("A", armA, panel, Path.Combine(resultRoot, "state", "vocab-merges-arm-A.json"));
        var repairB = RunRepair("B", armB, panel, Path.Combine(resultRoot, "state", "vocab-merges-arm-B.json"));

        wholeRun.Stop();

        // ── Stage 7. The raw data.
        var process = Process.GetCurrentProcess();

        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            что_это = "состояние ДО назначенных плеч: состав данных, проверка измерителя, настоящий ноль без обучения и тривиальное правило без выученных слияний",
            состав_данных = dataInventory,
            проверка_измерителя = instrument,
            настоящий_ноль_обучение_не_исполнялось = coldObservation,
            тривиальное_правило_ноль_выученных_слияний = trivialRule
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            что_это = "полные сырые выходы двух назначенных плеч по каждой из двадцати строк: токены, эталон, сборка обратно",
            плечо_A_запрошено_629 = armA,
            плечо_B_запрошено_2048 = armB
        });

        var stateEqual = armA.StateAfterTrain.SerializerSha == armB.StateAfterTrain.SerializerSha;

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            что_это = "состояние ПОСЛЕ прогона: сравнение плеч, доказательство границы обучение/разбор, результат исправления",
            фактические_размеры_словаря = new
            {
                плечо_A = armA.ActualVocabSize,
                плечо_B = armB.ActualVocabSize,
                совпали = armA.ActualVocabSize == armB.ActualVocabSize,
                предсказанный_потолок = dataInventory.PredictedCeiling,
                потолок_не_превышен = armA.ActualVocabSize <= dataInventory.PredictedCeiling
                                      && armB.ActualVocabSize <= dataInventory.PredictedCeiling,
                запрошено_A = RequestedVocabArmA,
                запрошено_B = RequestedVocabArmB,
                запрошенный_размер_достигнут_A = armA.ActualVocabSize >= RequestedVocabArmA,
                запрошенный_размер_достигнут_B = armB.ActualVocabSize >= RequestedVocabArmB,
                причина_выхода_из_цикла = armA.ActualVocabSize < RequestedVocabArmA
                    ? "пары кончились (BpeTokenizer.cs строка 72): ограничитель — корпус, а не запрос"
                    : "запрошенный размер достигнут (BpeTokenizer.cs строка 69)"
            },
            обученные_состояния_двух_плеч_совпали = new
            {
                по_отпечатку_сериализации = stateEqual,
                по_отпечатку_поведения = armA.StateAfterTrain.BehaviourSha == armB.StateAfterTrain.BehaviourSha,
                смысл = stateEqual
                    ? "два запрошенных размера дали побайтово одно и то же обученное состояние: контраст ёмкости на этом корпусе отрицательный и честный"
                    : "обученные состояния плеч различаются"
            },
            граница_обучение_против_разбора = new
            {
                плечо_A = armA.LearningBoundary,
                плечо_B = armB.LearningBoundary
            },
            исправление_дефекта_цены = new { плечо_A = repairA, плечо_B = repairB }
        });

        WriteJson(Path.Combine(resultRoot, "metrics.json"),
            BuildMetrics(dataInventory, trivialRule, coldObservation, armA, armB, repairA, repairB,
                         wholeRun.Elapsed.TotalSeconds, process));

        bool everythingMeasured =
            instrument.InstrumentVerdict == "ПРИГОДЕН"
            && armA.RoundtripExactCount == panel.Length
            && armB.RoundtripExactCount == panel.Length
            && armA.LearningBoundary.TrainChangedState
            && armB.LearningBoundary.TrainChangedState
            && !armA.LearningBoundary.EncodeChangedState
            && !armB.LearningBoundary.EncodeChangedState
            && repairA.OutputIdenticalToProduct
            && repairB.OutputIdenticalToProduct
            && repairA.ReplicaIdenticalToProduct
            && repairB.ReplicaIdenticalToProduct;

        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            execution_status = everythingMeasured ? "COMPLETED" : "PARTIAL",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            learning_unit = "таблица слияний словаря кусочков слов, BpeTokenizer.Train (01.Tokenizer/BpeTokenizer.cs строки 42-80)",
            learning_before_after = "отпечаток состояния до обучения против отпечатка после обучения, двумя независимыми способами, в обоих плечах; см. after.json раздел граница_обучение_против_разбора",
            hypothesis_status = armA.ActualVocabSize == armB.ActualVocabSize
                ? "NOT_SUPPORTED_IN_VALID_COMPARISON"
                : "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_text = "гипотеза паспорта: запрошенный размер словаря 629 против 2048 меняет плодовитость токенов и цену разбора на этом материале",
            neural_updates = 0,
            neural_updates_reason = "у словаря кусочков слов нет ни весов модели, ни оптимизатора; паспорт назначил ноль нейронных обновлений (строка 14 карточки)",
            budget_actual = new
            {
                назначено_паспортом = new { train = 2, encode = 40, decode = 40 },
                фактически_в_бюджете = new { train = _budgetedTrain, encode = _budgetedEncode, decode = _budgetedDecode },
                сверх_бюджета = new { train = _extraTrain, encode = _extraEncode, decode = _extraDecode },
                основание_сверхбюджетных = "прямое указание владельца: порог вырождения и результат тривиального правила рядом с каждым числом правильности; исправление найденного и повторное измерение; проверка собственной проверки вторым способом на эталоне"
            },
            total_seconds = wholeRun.Elapsed.TotalSeconds
        });

        Console.WriteLine($"Состав данных: различных кусков {dataInventory.DistinctChunks}, всего байт в них {dataInventory.DistinctChunkBytes}, потолок словаря {dataInventory.PredictedCeiling}.");
        Console.WriteLine($"Проверка измерителя: {instrument.InstrumentVerdict}.");
        Console.WriteLine($"Плечо A: запрошено {RequestedVocabArmA}, фактически {armA.ActualVocabSize}, слияний {armA.MergeCount}.");
        Console.WriteLine($"Плечо B: запрошено {RequestedVocabArmB}, фактически {armB.ActualVocabSize}, слияний {armB.MergeCount}.");
        Console.WriteLine($"Обученные состояния плеч совпали: {stateEqual}.");
        Console.WriteLine($"Экзамен, токенов: обучено {armA.ExamTokenTotal}, без обучения {trivialRule.ExamTokenTotal}.");
        Console.WriteLine($"Однобайтовый откат в экзамене: обучено {armA.ExamByteFallbackTokens}, без обучения {trivialRule.ExamByteFallbackTokens}.");
        Console.WriteLine($"Точная сборка обратно: плечо A {armA.RoundtripExactCount}/20, плечо B {armB.RoundtripExactCount}/20, тривиальное правило {trivialRule.RoundtripExactCount}/20, без обучения вообще {coldObservation.RoundtripExactCount}/20.");
        Console.WriteLine($"Обучение меняет состояние: A {armA.LearningBoundary.TrainChangedState}, B {armB.LearningBoundary.TrainChangedState}. Разбор меняет состояние: A {armA.LearningBoundary.EncodeChangedState}, B {armB.LearningBoundary.EncodeChangedState}.");
        Console.WriteLine($"Исправление цены, плечо A: склеек было {repairA.ProductMergePassCalls}, стало {repairA.FixedMergePassCalls}; выход совпал: {repairA.OutputIdenticalToProduct}.");
        Console.WriteLine($"Полное время {wholeRun.Elapsed.TotalSeconds:F3} с.");

        return everythingMeasured ? 0 : 3;
    }

    // ── The data ────────────────────────────────────────────────────────────

    private static string BuildTrainText()
    {
        var lines = new List<string>();
        foreach (var (source, target) in TrainLessons)
        {
            lines.Add(source);
            lines.Add(target);
        }
        // The separator is a line feed, without a final line feed.
        return string.Join("\n", lines);
    }

    private static string[] BuildExamStrings()
    {
        var lines = new List<string>();
        foreach (var (source, target) in ExamLessons)
        {
            lines.Add(source);
            lines.Add(target);
        }
        return lines.ToArray();
    }

    // ── The inventory of the data composition ───────────────────────────────

    public sealed class DataInventory
    {
        public int TrainLineCount { get; set; }
        public int TrainUtf8Bytes { get; set; }
        public int TrainUnicodeScalars { get; set; }
        public int TotalChunkOccurrences { get; set; }
        public int DistinctChunks { get; set; }
        public int DistinctChunkBytes { get; set; }
        public int MaxPossibleMergeRounds { get; set; }
        public int PredictedCeiling { get; set; }
        public List<object> Chunks { get; set; } = new();
        public int ExamStringCount { get; set; }
        public int ExamUtf8Bytes { get; set; }
        public int ExamUnicodeScalars { get; set; }
        public int ExamChunkOccurrences { get; set; }
        public int ExamChunksSeenInTrain { get; set; }
        public int ExamChunksUnseenInTrain { get; set; }
        public string? ExamNoveltyWarning { get; set; }
    }

    private static DataInventory BuildDataInventory(string trainText, string[] examStrings)
    {
        // We cut the training text by the PRODUCT splitter (01.Tokenizer/RegexSplitter.cs
        // lines 20-21) and not by our own copy of the regular expression.
        var occurrences = RegexSplitter.Split(trainText).ToList();
        var multiplicity = new Dictionary<string, int>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (var chunk in occurrences)
        {
            if (multiplicity.TryGetValue(chunk, out int seen))
            {
                multiplicity[chunk] = seen + 1;
            }
            else
            {
                multiplicity[chunk] = 1;
                order.Add(chunk);
            }
        }

        int distinctBytes = order.Sum(c => Encoding.UTF8.GetByteCount(c));

        var inventory = new DataInventory
        {
            TrainLineCount = TrainLessons.Length * 2,
            TrainUtf8Bytes = Encoding.UTF8.GetByteCount(trainText),
            TrainUnicodeScalars = CountScalars(trainText),
            TotalChunkOccurrences = occurrences.Count,
            DistinctChunks = order.Count,
            DistinctChunkBytes = distinctBytes,
            // Every round of training adds one token and decreases the total length of
            // the representatives by at least one; all pieces must shrink to
            // one token. Hence the ceiling.
            MaxPossibleMergeRounds = distinctBytes - order.Count,
            PredictedCeiling = 256 + distinctBytes - order.Count
        };

        foreach (var chunk in order)
        {
            inventory.Chunks.Add(new
            {
                кусок = chunk,
                байт = Encoding.UTF8.GetByteCount(chunk),
                знаков = CountScalars(chunk),
                встречается_раз = multiplicity[chunk]
            });
        }

        var trainChunkSet = new HashSet<string>(order, StringComparer.Ordinal);
        int examOccurrences = 0, seenInTrain = 0, unseen = 0;
        foreach (var s in examStrings)
        {
            foreach (var chunk in RegexSplitter.Split(s))
            {
                examOccurrences++;
                if (trainChunkSet.Contains(chunk)) seenInTrain++; else unseen++;
            }
        }

        inventory.ExamStringCount = examStrings.Length;
        inventory.ExamUtf8Bytes = examStrings.Sum(Encoding.UTF8.GetByteCount);
        inventory.ExamUnicodeScalars = examStrings.Sum(CountScalars);
        inventory.ExamChunkOccurrences = examOccurrences;
        inventory.ExamChunksSeenInTrain = seenInTrain;
        inventory.ExamChunksUnseenInTrain = unseen;
        inventory.ExamNoveltyWarning = unseen == 0
            ? "ГЛАВНОЕ ОГРАНИЧЕНИЕ ВЫВОДА: ни одного незнакомого куска в экзамене нет. Экзаменационные строки — новые перестановки учебных кусков. Низкая плодовитость на них доказывает, что словарь выучил виденные куски, и НЕ доказывает способность разбирать незнакомые слова."
            : $"незнакомых кусков в экзамене: {unseen} из {examOccurrences}";

        return inventory;
    }

    private static int CountScalars(string s)
    {
        // The passport requires counting Unicode characters by enumerating runes and not by the length
        // in code units (line 14 of the card).
        int n = 0;
        foreach (var _ in s.EnumerateRunes()) n++;
        return n;
    }

    // ── State fingerprints: two independent ways ────────────────────────────

    public sealed class StateFingerprint
    {
        public string Label { get; set; } = "";
        public string SerializerSha { get; set; } = "";
        public string BehaviourSha { get; set; } = "";
        public int VocabSize { get; set; }
        public int EosToken { get; set; }
        public int MergeCount { get; set; }
    }

    // Way 1: the public computation of the product fingerprint (BpeTokenizer.cs lines 176-179).
    // Way 2: the fingerprint of the OBSERVED BEHAVIOUR, sequences of tokens on
    // a constant set of probes plus a direct reading of the vocabulary size. Way 2 does not use
    // the serialization of the state at all, so one and the same error in
    // the serialization cannot make both ways green at the same time.
    private static StateFingerprint Fingerprint(BpeTokenizer t, string label, bool countAsExtra = true)
    {
        var behaviour = new StringBuilder();
        behaviour.Append("vocab=").Append(t.VocabSize.ToString(CultureInfo.InvariantCulture)).Append(';');
        foreach (var probe in FingerprintProbes)
        {
            var ids = countAsExtra ? EncodeExtra(t, probe) : t.Encode(probe);
            behaviour.Append(string.Join(",", ids)).Append(';');
        }

        int mergeCount = 0;
        if (t.VocabSize > 0)
        {
            try { mergeCount = LearnedMergeTable.ReadFrom(t).Count; }
            catch { mergeCount = -1; }
        }

        return new StateFingerprint
        {
            Label = label,
            SerializerSha = t.ComputeStateSha256(),
            BehaviourSha = Sha256OfText(behaviour.ToString()),
            VocabSize = t.VocabSize,
            EosToken = t.EosToken,
            MergeCount = mergeCount
        };
    }

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // ── The check of the meter on references with an answer known in advance ──

    public sealed class InstrumentCalibration
    {
        public string KnownEqualCaseDescription { get; set; } = "";
        public bool SerializerSaidEqual { get; set; }
        public bool BehaviourSaidEqual { get; set; }
        public bool SerializerCorrectOnEqualCase { get; set; }
        public bool BehaviourCorrectOnEqualCase { get; set; }

        public string KnownDifferentCaseDescription { get; set; } = "";
        public bool SerializerSaidDifferent { get; set; }
        public bool BehaviourSaidDifferent { get; set; }
        public bool SerializerCorrectOnDifferentCase { get; set; }
        public bool BehaviourCorrectOnDifferentCase { get; set; }

        public string InstrumentVerdict { get; set; } = "";
        public string WhyThisCheckExists { get; set; } = "";
    }

    private static InstrumentCalibration CalibrateFingerprintInstrument(string trainText)
    {
        // Reference 1 with the known answer "the same": two vocabularies trained on
        // one text with one requested size.
        var same1 = new BpeTokenizer();
        TrainExtra(same1, trainText, RequestedVocabArmA);
        var same2 = new BpeTokenizer();
        TrainExtra(same2, trainText, RequestedVocabArmA);

        // Reference 2 with the known answer "different": a vocabulary trained on ANOTHER
        // text. If the way of the fingerprint does not distinguish these two states, it is broken.
        var other = new BpeTokenizer();
        TrainExtra(other, string.Join("\n", Controls), RequestedVocabArmA);

        var fSame1 = Fingerprint(same1, "эталон-одинаково-1");
        var fSame2 = Fingerprint(same2, "эталон-одинаково-2");
        var fOther = Fingerprint(other, "эталон-различно");

        var calibration = new InstrumentCalibration
        {
            WhyThisCheckExists = "собственная проверка может быть зелёной ложно, если одна и та же неверная идиома применена в обоих сравниваемых местах. Поэтому оба способа отпечатка сначала проверяются на эталонах, где правильный ответ известен заранее.",
            KnownEqualCaseDescription = "два словаря, обученных на одном и том же учебном тексте с одним запрошенным размером; правильный ответ известен заранее: одинаково",
            SerializerSaidEqual = fSame1.SerializerSha == fSame2.SerializerSha,
            BehaviourSaidEqual = fSame1.BehaviourSha == fSame2.BehaviourSha,
            KnownDifferentCaseDescription = "словарь на учебном тексте против словаря на контрольных строках; правильный ответ известен заранее: различно",
            SerializerSaidDifferent = fSame1.SerializerSha != fOther.SerializerSha,
            BehaviourSaidDifferent = fSame1.BehaviourSha != fOther.BehaviourSha
        };

        calibration.SerializerCorrectOnEqualCase = calibration.SerializerSaidEqual;
        calibration.BehaviourCorrectOnEqualCase = calibration.BehaviourSaidEqual;
        calibration.SerializerCorrectOnDifferentCase = calibration.SerializerSaidDifferent;
        calibration.BehaviourCorrectOnDifferentCase = calibration.BehaviourSaidDifferent;

        bool allCorrect = calibration.SerializerCorrectOnEqualCase
                          && calibration.BehaviourCorrectOnEqualCase
                          && calibration.SerializerCorrectOnDifferentCase
                          && calibration.BehaviourCorrectOnDifferentCase;

        calibration.InstrumentVerdict = allCorrect
            ? "ПРИГОДЕН"
            : "СЛОМАН: хотя бы один способ отпечатка дал неверный ответ на эталоне с заранее известным ответом; выводы об отпечатках недействительны";

        return calibration;
    }

    // ── The measurement of one line ─────────────────────────────────────────

    public sealed class StringMeasurement
    {
        public string Kind { get; set; } = "";
        public string Id { get; set; } = "";
        public string Text { get; set; } = "";
        public string GoldUtf8Hex { get; set; } = "";
        public int GoldUtf8ByteCount { get; set; }
        public int GoldUnicodeScalarCount { get; set; }
        public int ChunkCount { get; set; }
        public List<int> Tokens { get; set; } = new();
        public int TokenCount { get; set; }
        public int ByteFallbackTokens { get; set; }
        public double ByteFallbackShare { get; set; }
        public double TokensPerScalar { get; set; }
        public bool AtMinimalTokenCount { get; set; }
        public string Decoded { get; set; } = "";
        public bool RoundtripExact { get; set; }
        public double PrefixCoverageInContextWindow { get; set; }
    }

    private static StringMeasurement Measure(BpeTokenizer t, string kind, string id, string text, bool budgeted)
    {
        var ids = budgeted ? EncodeBudgeted(t, text) : EncodeExtra(t, text);
        var decoded = budgeted ? DecodeBudgeted(t, ids) : DecodeExtra(t, ids);

        var goldBytes = Encoding.UTF8.GetBytes(text);
        int chunks = RegexSplitter.Split(text).Count();
        int fallback = ids.Count(x => x < 256);
        int scalars = CountScalars(text);

        return new StringMeasurement
        {
            Kind = kind,
            Id = id,
            Text = text,
            GoldUtf8Hex = Convert.ToHexString(goldBytes).ToLowerInvariant(),
            GoldUtf8ByteCount = goldBytes.Length,
            GoldUnicodeScalarCount = scalars,
            ChunkCount = chunks,
            Tokens = ids,
            TokenCount = ids.Count,
            ByteFallbackTokens = fallback,
            ByteFallbackShare = ids.Count == 0 ? 0d : (double)fallback / ids.Count,
            TokensPerScalar = scalars == 0 ? 0d : (double)ids.Count / scalars,
            // The minimal possible number of tokens is one per piece: merges
            // do not cross the boundary of a piece (BpeTokenizer.cs lines 128-133).
            AtMinimalTokenCount = ids.Count == chunks,
            Decoded = decoded,
            // The reference is the EXACT original bytes and not a string comparison after
            // a normalization; therefore we compare bytes.
            RoundtripExact = Encoding.UTF8.GetBytes(decoded).AsSpan().SequenceEqual(goldBytes),
            PrefixCoverageInContextWindow = ids.Count == 0
                ? 1d
                : (double)Math.Min(ids.Count, ContextWindowTokens) / ids.Count
        };
    }

    // ── The real zero: training was not performed ───────────────────────────

    public sealed class ColdObservation
    {
        public string WhatThisIs { get; set; } = "";
        public int VocabSize { get; set; }
        public int EosToken { get; set; }
        public int RoundtripExactCount { get; set; }
        public int PanelSize { get; set; }
        public int TotalTokens { get; set; }
        public int EmptyDecodeCount { get; set; }
        public string Defect { get; set; } = "";
        public List<StringMeasurement> Strings { get; set; } = new();
    }

    private static ColdObservation ObserveColdInstance(string[] panel)
    {
        // A fresh instance: the vocabulary is EMPTY (BpeTokenizer.cs line 23), the 256 base
        // bytes are created only inside the training (lines 48-49).
        var cold = new BpeTokenizer();

        var result = new ColdObservation
        {
            WhatThisIs = "настоящий ноль: метод обучения не вызывался ни разу. Это не ошибка и не «не измерено», а состояние «обучение не исполнялось».",
            VocabSize = cold.VocabSize,
            EosToken = cold.EosToken,
            PanelSize = panel.Length
        };

        for (int i = 0; i < panel.Length; i++)
        {
            var m = Measure(cold, i < 16 ? "экзамен" : "контроль", $"cold-{i + 1:00}", panel[i], budgeted: false);
            result.Strings.Add(m);
            if (m.RoundtripExact) result.RoundtripExactCount++;
            if (m.Decoded.Length == 0) result.EmptyDecodeCount++;
            result.TotalTokens += m.TokenCount;
        }

        result.Defect = result.EmptyDecodeCount > 0
            ? "НАЙДЕН ДЕФЕКТ: разбор на необученном экземпляре работает и выдаёт номера байтов, но сборка обратно возвращает пустую строку, потому что на каждый неизвестный номер подставляется ноль байтов (BpeTokenizer.cs строка 142). Ни исключения, ни признака ошибки нет — потеря текста молчаливая."
            : "сборка обратно на необученном экземпляре текст не потеряла";

        return result;
    }

    // ── The trivial rule: training was called but did not learn a single merge ─

    public sealed class TrivialRuleResult
    {
        public string WhatThisIs { get; set; } = "";
        public int RequestedVocab { get; set; }
        public int ActualVocabSize { get; set; }
        public int MergeCount { get; set; }
        public int RoundtripExactCount { get; set; }
        public int PanelSize { get; set; }
        public int ExamTokenTotal { get; set; }
        public int ExamByteFallbackTokens { get; set; }
        public int ExamStringsAtMinimalTokenCount { get; set; }
        public int ControlsWithoutByteFallback { get; set; }
        public double ExamTokensPerScalar { get; set; }
        public double ExamSourceTokensPerScalar { get; set; }
        public double ExamTargetTokensPerScalar { get; set; }
        public List<StringMeasurement> Strings { get; set; } = new();
    }

    private static TrivialRuleResult RunZeroLearningBaseline(string trainText, string[] panel)
    {
        // The requested size 256: the condition of the training loop (BpeTokenizer.cs line 69)
        // is false at once, not a single merge is learned, but the 256 base bytes
        // are created. This is the honest "trivial rule without training" on the same
        // product path.
        var baseline = new BpeTokenizer();
        TrainExtra(baseline, trainText, 256);

        var result = new TrivialRuleResult
        {
            WhatThisIs = "тривиальное правило без обучения: продуктовый метод обучения вызван с запрошенным размером 256, поэтому ни одного слияния не выучено. Разбор даёт по одному токену на байт.",
            RequestedVocab = 256,
            ActualVocabSize = baseline.VocabSize,
            MergeCount = LearnedMergeTable.ReadFrom(baseline).Count,
            PanelSize = panel.Length
        };

        int examScalars = 0, srcTokens = 0, srcScalars = 0, tgtTokens = 0, tgtScalars = 0;
        for (int i = 0; i < panel.Length; i++)
        {
            bool isExam = i < 16;
            var m = Measure(baseline, isExam ? "экзамен" : "контроль", $"trivial-{i + 1:00}", panel[i], budgeted: false);
            result.Strings.Add(m);
            if (m.RoundtripExact) result.RoundtripExactCount++;
            if (isExam)
            {
                result.ExamTokenTotal += m.TokenCount;
                result.ExamByteFallbackTokens += m.ByteFallbackTokens;
                examScalars += m.GoldUnicodeScalarCount;
                if (m.AtMinimalTokenCount) result.ExamStringsAtMinimalTokenCount++;
                if (i % 2 == 0) { srcTokens += m.TokenCount; srcScalars += m.GoldUnicodeScalarCount; }
                else { tgtTokens += m.TokenCount; tgtScalars += m.GoldUnicodeScalarCount; }
            }
            else if (m.ByteFallbackTokens == 0)
            {
                result.ControlsWithoutByteFallback++;
            }
        }

        result.ExamTokensPerScalar = examScalars == 0 ? 0 : (double)result.ExamTokenTotal / examScalars;
        result.ExamSourceTokensPerScalar = srcScalars == 0 ? 0 : (double)srcTokens / srcScalars;
        result.ExamTargetTokensPerScalar = tgtScalars == 0 ? 0 : (double)tgtTokens / tgtScalars;
        return result;
    }

    // ── An arm of the passport ──────────────────────────────────────────────

    public sealed class LearningBoundary
    {
        public string WhatIsProven { get; set; } = "";
        public bool TrainChangedState { get; set; }
        public bool TrainChangedStateByBehaviour { get; set; }
        public bool EncodeChangedState { get; set; }
        public bool EncodeChangedStateByBehaviour { get; set; }
        public bool DecodeChangedState { get; set; }
        public bool DecodeChangedStateByBehaviour { get; set; }
        public bool BothMethodsAgree { get; set; }
    }

    public sealed class ArmResult
    {
        public string Arm { get; set; } = "";
        public int RequestedVocab { get; set; }
        public int ActualVocabSize { get; set; }
        public int MergeCount { get; set; }
        public bool RequestedSizeReached { get; set; }
        public string ExitReason { get; set; } = "";
        public double TrainSeconds { get; set; }
        public long TrainAllocatedBytes { get; set; }
        public long TrainRetainedBytesDelta { get; set; }
        public double PanelEncodeSeconds { get; set; }
        public double PanelDecodeSeconds { get; set; }
        public int SerializedStateBytes { get; set; }
        public StateFingerprint StateBeforeTrain { get; set; } = new();
        public StateFingerprint StateAfterTrain { get; set; } = new();
        public StateFingerprint StateAfterPanelEncode { get; set; } = new();
        public StateFingerprint StateAfterPanelDecode { get; set; } = new();
        public LearningBoundary LearningBoundary { get; set; } = new();
        public int RoundtripExactCount { get; set; }
        public int PanelSize { get; set; }
        public int ExamTokenTotal { get; set; }
        public int ExamByteFallbackTokens { get; set; }
        public int ExamStringsAtMinimalTokenCount { get; set; }
        public int ControlsWithoutByteFallback { get; set; }
        public double ExamTokensPerScalar { get; set; }
        public double ExamSourceTokensPerScalar { get; set; }
        public double ExamTargetTokensPerScalar { get; set; }
        public double WorstTargetPrefixCoverage { get; set; }
        public int LongestTargetTokenCount { get; set; }
        public List<StringMeasurement> Strings { get; set; } = new();
    }

    private static ArmResult RunArm(string arm, int requested, string trainText, string[] panel, string resultRoot)
    {
        var result = new ArmResult { Arm = arm, RequestedVocab = requested, PanelSize = panel.Length };
        var tokenizer = new BpeTokenizer();

        // Point 1: before training.
        result.StateBeforeTrain = Fingerprint(tokenizer, $"плечо-{arm}-до-обучения");

        long allocBefore = GC.GetTotalAllocatedBytes(precise: true);
        long heapBefore = GC.GetTotalMemory(forceFullCollection: false);
        var trainClock = Stopwatch.StartNew();
        TrainBudgeted(tokenizer, trainText, requested);      // REAL TRAINING
        trainClock.Stop();
        result.TrainSeconds = trainClock.Elapsed.TotalSeconds;
        result.TrainAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocBefore;
        result.TrainRetainedBytesDelta = GC.GetTotalMemory(forceFullCollection: false) - heapBefore;

        // Point 2: after training.
        result.StateAfterTrain = Fingerprint(tokenizer, $"плечо-{arm}-после-обучения");
        result.ActualVocabSize = tokenizer.VocabSize;
        result.MergeCount = result.StateAfterTrain.MergeCount;
        result.RequestedSizeReached = result.ActualVocabSize >= requested;
        result.ExitReason = result.RequestedSizeReached
            ? "цикл вышел по достижению запрошенного размера (BpeTokenizer.cs строка 69)"
            : "цикл вышел по исчерпанию соседних пар (BpeTokenizer.cs строка 72): ограничителем оказался корпус, а не запрос, и запрошенный размер не сообщён вызывающему никак";

        using (var stateBuffer = new MemoryStream())
        {
            tokenizer.Save(stateBuffer);
            result.SerializedStateBytes = (int)stateBuffer.Length;
        }

        // Twenty parses and twenty assemblies back: the budget of the passport.
        // The time of the parsing and of the assembly is measured separately.
        var encodeClock = new Stopwatch();
        var decodeClock = new Stopwatch();
        int examScalars = 0, srcTokens = 0, srcScalars = 0, tgtTokens = 0, tgtScalars = 0;
        result.WorstTargetPrefixCoverage = 1d;

        for (int i = 0; i < panel.Length; i++)
        {
            bool isExam = i < 16;
            string text = panel[i];

            encodeClock.Start();
            var ids = EncodeBudgeted(tokenizer, text);
            encodeClock.Stop();

            decodeClock.Start();
            var decoded = DecodeBudgeted(tokenizer, ids);
            decodeClock.Stop();

            var goldBytes = Encoding.UTF8.GetBytes(text);
            int chunks = RegexSplitter.Split(text).Count();
            int fallback = ids.Count(x => x < 256);
            int scalars = CountScalars(text);
            var m = new StringMeasurement
            {
                Kind = isExam ? (i % 2 == 0 ? "экзамен-источник" : "экзамен-перевод") : "контроль",
                Id = isExam ? $"e{i / 2 + 1}{(i % 2 == 0 ? "source" : "target")}" : $"control-{i - 15}",
                Text = text,
                GoldUtf8Hex = Convert.ToHexString(goldBytes).ToLowerInvariant(),
                GoldUtf8ByteCount = goldBytes.Length,
                GoldUnicodeScalarCount = scalars,
                ChunkCount = chunks,
                Tokens = ids,
                TokenCount = ids.Count,
                ByteFallbackTokens = fallback,
                ByteFallbackShare = ids.Count == 0 ? 0d : (double)fallback / ids.Count,
                TokensPerScalar = scalars == 0 ? 0d : (double)ids.Count / scalars,
                AtMinimalTokenCount = ids.Count == chunks,
                Decoded = decoded,
                RoundtripExact = Encoding.UTF8.GetBytes(decoded).AsSpan().SequenceEqual(goldBytes),
                PrefixCoverageInContextWindow = ids.Count == 0
                    ? 1d
                    : (double)Math.Min(ids.Count, ContextWindowTokens) / ids.Count
            };
            result.Strings.Add(m);

            if (m.RoundtripExact) result.RoundtripExactCount++;
            if (isExam)
            {
                result.ExamTokenTotal += m.TokenCount;
                result.ExamByteFallbackTokens += m.ByteFallbackTokens;
                examScalars += scalars;
                if (m.AtMinimalTokenCount) result.ExamStringsAtMinimalTokenCount++;
                if (i % 2 == 0) { srcTokens += m.TokenCount; srcScalars += scalars; }
                else
                {
                    tgtTokens += m.TokenCount;
                    tgtScalars += scalars;
                    if (m.PrefixCoverageInContextWindow < result.WorstTargetPrefixCoverage)
                        result.WorstTargetPrefixCoverage = m.PrefixCoverageInContextWindow;
                    if (m.TokenCount > result.LongestTargetTokenCount)
                        result.LongestTargetTokenCount = m.TokenCount;
                }
            }
            else if (m.ByteFallbackTokens == 0)
            {
                result.ControlsWithoutByteFallback++;
            }
        }

        result.PanelEncodeSeconds = encodeClock.Elapsed.TotalSeconds;
        result.PanelDecodeSeconds = decodeClock.Elapsed.TotalSeconds;
        result.ExamTokensPerScalar = examScalars == 0 ? 0 : (double)result.ExamTokenTotal / examScalars;
        result.ExamSourceTokensPerScalar = srcScalars == 0 ? 0 : (double)srcTokens / srcScalars;
        result.ExamTargetTokensPerScalar = tgtScalars == 0 ? 0 : (double)tgtTokens / tgtScalars;

        // Point 3: after twenty parses. Point 4: after twenty assemblies back.
        result.StateAfterPanelEncode = Fingerprint(tokenizer, $"плечо-{arm}-после-разборов");
        result.StateAfterPanelDecode = Fingerprint(tokenizer, $"плечо-{arm}-после-сборок-обратно");

        result.LearningBoundary = new LearningBoundary
        {
            WhatIsProven = "обучение словаря кусочков слов меняет состояние — это настоящее обучение. Разбор текста в токены и сборка обратно состояние не меняют — это НЕ обучение. Проверено двумя независимыми способами отпечатка.",
            TrainChangedState = result.StateBeforeTrain.SerializerSha != result.StateAfterTrain.SerializerSha,
            TrainChangedStateByBehaviour = result.StateBeforeTrain.BehaviourSha != result.StateAfterTrain.BehaviourSha,
            EncodeChangedState = result.StateAfterTrain.SerializerSha != result.StateAfterPanelEncode.SerializerSha,
            EncodeChangedStateByBehaviour = result.StateAfterTrain.BehaviourSha != result.StateAfterPanelEncode.BehaviourSha,
            DecodeChangedState = result.StateAfterPanelEncode.SerializerSha != result.StateAfterPanelDecode.SerializerSha,
            DecodeChangedStateByBehaviour = result.StateAfterPanelEncode.BehaviourSha != result.StateAfterPanelDecode.BehaviourSha
        };
        result.LearningBoundary.BothMethodsAgree =
            result.LearningBoundary.TrainChangedState == result.LearningBoundary.TrainChangedStateByBehaviour
            && result.LearningBoundary.EncodeChangedState == result.LearningBoundary.EncodeChangedStateByBehaviour
            && result.LearningBoundary.DecodeChangedState == result.LearningBoundary.DecodeChangedStateByBehaviour;

        // The saved trained state as separate files, as the passport asks.
        tokenizer.Save(Path.Combine(resultRoot, "state", $"vocab-merges-arm-{arm}.json"));
        WriteJson(Path.Combine(resultRoot, "state", $"fingerprints-arm-{arm}.json"), new
        {
            точка_1_до_обучения = result.StateBeforeTrain,
            точка_2_после_обучения = result.StateAfterTrain,
            точка_3_после_двадцати_разборов = result.StateAfterPanelEncode,
            точка_4_после_двадцати_сборок_обратно = result.StateAfterPanelDecode,
            вывод = result.LearningBoundary
        });

        return result;
    }

    // ── The correction of the found price defect ────────────────────────────

    public sealed class RepairResult
    {
        public string Arm { get; set; } = "";
        public string DefectFound { get; set; } = "";
        public string RepairApplied { get; set; } = "";
        public string Oracle { get; set; } = "";
        public bool ReplicaIdenticalToProduct { get; set; }
        public bool OutputIdenticalToProduct { get; set; }
        public bool FixedRoundtripExactOnAll { get; set; }
        public int StringsChecked { get; set; }

        public long ProductMergePassCalls { get; set; }
        public long ProductPairComparisons { get; set; }
        public long ProductTableLookups { get; set; }
        public long ProductMergesApplied { get; set; }

        public long FixedMergePassCalls { get; set; }
        public long FixedPairComparisons { get; set; }
        public long FixedTableLookups { get; set; }
        public long FixedMergesApplied { get; set; }

        public double MergePassCallsReductionTimes { get; set; }
        public double PairComparisonsReductionTimes { get; set; }
        public double ProductReplicaSeconds { get; set; }
        public double FixedSeconds { get; set; }
        public double TimerResolutionSeconds { get; set; }
        public string CostHonestyNote { get; set; } = "";
    }

    private static RepairResult RunRepair(string arm, ArmResult armResult, string[] panel, string statePath)
    {
        // The trained state of the arm is taken from the already saved file through
        // the public load (BpeTokenizer.cs lines 208-236). Training is NOT called
        // again: only the learned table of merges is needed.
        var table = LearnedMergeTable.ReadFrom(BpeTokenizer.Load(statePath));

        var repair = new RepairResult
        {
            Arm = arm,
            StringsChecked = panel.Length,
            DefectFound = "применение слияний проходит по ВСЕЙ таблице слияний для КАЖДОГО куска (01.Tokenizer/BpeTokenizer.cs строка 656), поэтому цена разбора растёт вместе с размером выученного словаря даже для куска из одного байта",
            RepairApplied = "для каждого куска берётся только слияние с наименьшим номером из реально присутствующих в этом куске, и так повторяется, пока такие есть (src/BpeEncodeCostFix.cs, класс FixedEncode)",
            Oracle = "исправление считается верным только если даёт побайтово ТЕ ЖЕ последовательности токенов, что настоящий продуктовый разбор, на всех строках; расхождение означает промах исправления, а не выигрыш",
            TimerResolutionSeconds = 1d / Stopwatch.Frequency
        };

        var productCounters = new EncodeWorkCounters();
        var fixedCounters = new EncodeWorkCounters();
        var replicaOutputs = new List<List<int>>();
        var fixedOutputs = new List<List<int>>();

        var replicaClock = Stopwatch.StartNew();
        foreach (var s in panel) replicaOutputs.Add(ProductEncodeReplica.Encode(s, table, productCounters));
        replicaClock.Stop();

        var fixedClock = Stopwatch.StartNew();
        foreach (var s in panel) fixedOutputs.Add(FixedEncode.Encode(s, table, fixedCounters));
        fixedClock.Stop();

        repair.ReplicaIdenticalToProduct = true;
        repair.OutputIdenticalToProduct = true;
        repair.FixedRoundtripExactOnAll = true;

        for (int i = 0; i < panel.Length; i++)
        {
            var productTokens = armResult.Strings[i].Tokens;
            if (!replicaOutputs[i].SequenceEqual(productTokens)) repair.ReplicaIdenticalToProduct = false;
            if (!fixedOutputs[i].SequenceEqual(productTokens)) repair.OutputIdenticalToProduct = false;
        }

        repair.ProductMergePassCalls = productCounters.MergePassCalls;
        repair.ProductPairComparisons = productCounters.PairComparisons;
        repair.ProductTableLookups = productCounters.TableLookups;
        repair.ProductMergesApplied = productCounters.MergesApplied;
        repair.FixedMergePassCalls = fixedCounters.MergePassCalls;
        repair.FixedPairComparisons = fixedCounters.PairComparisons;
        repair.FixedTableLookups = fixedCounters.TableLookups;
        repair.FixedMergesApplied = fixedCounters.MergesApplied;
        repair.MergePassCallsReductionTimes = fixedCounters.MergePassCalls == 0
            ? 0 : (double)productCounters.MergePassCalls / fixedCounters.MergePassCalls;
        repair.PairComparisonsReductionTimes = fixedCounters.PairComparisons == 0
            ? 0 : (double)productCounters.PairComparisons / fixedCounters.PairComparisons;
        repair.ProductReplicaSeconds = replicaClock.Elapsed.TotalSeconds;
        repair.FixedSeconds = fixedClock.Elapsed.TotalSeconds;
        repair.CostHonestyNote = "три вида операций считаются раздельно и НЕ складываются: сравнение двух целых чисел дешевле обращения к таблице слияний. Исправление убирает проходы по всей таблице, но добавляет обращения к таблице. Время — один прогон, порядок исполнения и разогрев не контролировались, поэтому причину разницы во времени доказанной не называю; достоверны здесь счётчики операций, а не время.";

        return repair;
    }

    // ── Summary readings with the threshold of degeneration ─────────────────

    private static object BuildMetrics(
        DataInventory inv, TrivialRuleResult trivial, ColdObservation cold,
        ArmResult a, ArmResult b, RepairResult ra, RepairResult rb,
        double totalSeconds, Process process)
    {
        return new
        {
            что_это = "сводные показатели. Рядом с КАЖДЫМ числом правильности стоят два поля: порог вырождения (какое значение достижимо вообще без обучения) и результат тривиального правила. Это поля, а не слова в прозе.",

            ограничитель_вывода = inv.ExamNoveltyWarning,

            правильность = new object[]
            {
                new
                {
                    показатель = "точная сборка обратно, строк из двадцати",
                    плечо_A = a.RoundtripExactCount,
                    плечо_B = b.RoundtripExactCount,
                    из_возможных = a.PanelSize,
                    порог_вырождения = trivial.PanelSize,
                    порог_вырождения_пояснение = "словарь без единого выученного слияния даёт точную сборку обратно на всех строках: сборка просто склеивает байты токенов",
                    результат_тривиального_правила_без_обучения = trivial.RoundtripExactCount,
                    результат_при_полном_отсутствии_обучения = cold.RoundtripExactCount,
                    показатель_вырожден = trivial.RoundtripExactCount >= a.RoundtripExactCount,
                    вывод = trivial.RoundtripExactCount >= a.RoundtripExactCount
                        ? "ВЫРОЖДЕН: тривиальное правило даёт столько же. Этот показатель об обучении не говорит ничего и не может служить доказательством выученного навыка."
                        : "обучение даёт больше тривиального правила"
                },
                new
                {
                    показатель = "экзаменационных строк разобрано минимально возможным числом токенов, из шестнадцати",
                    плечо_A = a.ExamStringsAtMinimalTokenCount,
                    плечо_B = b.ExamStringsAtMinimalTokenCount,
                    из_возможных = 16,
                    порог_вырождения = 0,
                    порог_вырождения_пояснение = "без выученных слияний строка из нескольких байтов не может разобраться в число токенов, равное числу кусков",
                    результат_тривиального_правила_без_обучения = trivial.ExamStringsAtMinimalTokenCount,
                    показатель_вырожден = trivial.ExamStringsAtMinimalTokenCount >= a.ExamStringsAtMinimalTokenCount,
                    вывод = "здесь обучение действительно превосходит тривиальное правило, но только на кусках, которые словарь видел в обучении"
                },
                new
                {
                    показатель = "контрольных строк без однобайтового отката, из четырёх",
                    плечо_A = a.ControlsWithoutByteFallback,
                    плечо_B = b.ControlsWithoutByteFallback,
                    из_возможных = 4,
                    порог_вырождения = 0,
                    результат_тривиального_правила_без_обучения = trivial.ControlsWithoutByteFallback,
                    показатель_вырожден = trivial.ControlsWithoutByteFallback >= a.ControlsWithoutByteFallback
                },
                new
                {
                    показатель = "однобайтовый откат в экзамене, токенов",
                    плечо_A = a.ExamByteFallbackTokens,
                    плечо_B = b.ExamByteFallbackTokens,
                    порог_вырождения = trivial.ExamTokenTotal,
                    порог_вырождения_пояснение = "без обучения ВСЕ токены экзамена — однобайтовый откат",
                    результат_тривиального_правила_без_обучения = trivial.ExamByteFallbackTokens,
                    чем_меньше_тем_лучше = true
                }
            },

            ёмкость = new
            {
                запрошено_плечо_A = a.RequestedVocab,
                фактически_плечо_A = a.ActualVocabSize,
                слияний_плечо_A = a.MergeCount,
                запрошено_плечо_B = b.RequestedVocab,
                фактически_плечо_B = b.ActualVocabSize,
                слияний_плечо_B = b.MergeCount,
                фактические_размеры_совпали = a.ActualVocabSize == b.ActualVocabSize,
                потолок_из_состава_данных = inv.PredictedCeiling,
                потолок_как_посчитан = $"256 базовых токенов плюс не более ({inv.DistinctChunkBytes} байт в различных куска) минус ({inv.DistinctChunks} различных кусков) = {inv.PredictedCeiling}",
                причина_выхода_A = a.ExitReason,
                причина_выхода_B = b.ExitReason,
                запрошенный_размер_достигнут_A = a.RequestedSizeReached,
                запрошенный_размер_достигнут_B = b.RequestedSizeReached,
                размер_сохранённого_состояния_байт_A = a.SerializedStateBytes,
                размер_сохранённого_состояния_байт_B = b.SerializedStateBytes
            },

            плодовитость_и_цена_подготовки = new
            {
                экзамен_токенов_обучено_A = a.ExamTokenTotal,
                экзамен_токенов_обучено_B = b.ExamTokenTotal,
                экзамен_токенов_тривиальное_правило = trivial.ExamTokenTotal,
                экзамен_знаков = inv.ExamUnicodeScalars,
                экзамен_байт = inv.ExamUtf8Bytes,
                токенов_на_знак_обучено_A = a.ExamTokensPerScalar,
                токенов_на_знак_обучено_B = b.ExamTokensPerScalar,
                токенов_на_знак_тривиальное_правило = trivial.ExamTokensPerScalar,
                токенов_на_знак_источники_обучено = a.ExamSourceTokensPerScalar,
                токенов_на_знак_источники_тривиальное = trivial.ExamSourceTokensPerScalar,
                токенов_на_знак_переводы_обучено = a.ExamTargetTokensPerScalar,
                токенов_на_знак_переводы_тривиальное = trivial.ExamTargetTokensPerScalar,
                сжатие_против_тривиального_правила_раз = a.ExamTokenTotal == 0 ? 0 : (double)trivial.ExamTokenTotal / a.ExamTokenTotal,
                покрытие_окна_2048_худшее_по_переводам_A = a.WorstTargetPrefixCoverage,
                покрытие_окна_2048_худшее_по_переводам_B = b.WorstTargetPrefixCoverage,
                самый_длинный_перевод_токенов_A = a.LongestTargetTokenCount,
                покрытие_окна_вырождено = "ДА: самый длинный перевод и после обучения, и без обучения на порядки короче 2048 токенов, поэтому покрытие равно 100% в любом случае и фактор не различает"
            },

            затраты = new
            {
                обучение_секунд_A = a.TrainSeconds,
                обучение_секунд_B = b.TrainSeconds,
                обучение_выделено_байт_A = a.TrainAllocatedBytes,
                обучение_выделено_байт_B = b.TrainAllocatedBytes,
                обучение_прирост_удержанной_памяти_байт_A = a.TrainRetainedBytesDelta,
                обучение_прирост_удержанной_памяти_байт_B = b.TrainRetainedBytesDelta,
                двадцать_разборов_секунд_A = a.PanelEncodeSeconds,
                двадцать_разборов_секунд_B = b.PanelEncodeSeconds,
                двадцать_сборок_обратно_секунд_A = a.PanelDecodeSeconds,
                двадцать_сборок_обратно_секунд_B = b.PanelDecodeSeconds,
                пик_рабочего_набора_процесса_байт = process.PeakWorkingSet64,
                полное_время_секунд = totalSeconds,
                слоёв_модели_всего = "не применяется: у словаря кусочков слов нет слоёв модели",
                слоёв_модели_обучаемых = "не применяется",
                уровней_единица_поток = "не применяется: обучаемая единица здесь — таблица слияний, она не обёрнута в уровень единицы или потока",
                нейронных_обновлений = 0
            },

            исправление_дефекта_цены = new
            {
                плечо_A = ra,
                плечо_B = rb
            },

            найденные_дефекты = new object[]
            {
                new
                {
                    дефект = "цена разбора растёт вместе с размером выученного словаря без пользы",
                    где = "01.Tokenizer/BpeTokenizer.cs строки 653-659, проход по всей таблице слияний для каждого куска",
                    измерено = $"вызовов склейки на двадцати строках: {ra.ProductMergePassCalls} до исправления против {ra.FixedMergePassCalls} после",
                    исправлено_и_измерено_повторно = ra.OutputIdenticalToProduct
                },
                new
                {
                    дефект = "необученный словарь молча теряет текст при сборке обратно",
                    где = "01.Tokenizer/BpeTokenizer.cs строка 142: на неизвестный номер токена подставляется ноль байтов",
                    измерено = $"пустых сборок обратно на необученном экземпляре: {cold.EmptyDecodeCount} из {cold.PanelSize}; точная сборка обратно {cold.RoundtripExactCount} из {cold.PanelSize}",
                    исправлено_и_измерено_повторно = false,
                    почему_не_исправлено = "исправление требует правки продуктового контракта сборки обратно, а назначенный фактор этого опыта — только размер словаря. Дефект записан как кандидат переноса для решения владельца."
                },
                new
                {
                    дефект = "недостижимый запрошенный размер словаря не сообщается вызывающему",
                    где = "01.Tokenizer/BpeTokenizer.cs строка 72: молчаливый выход из цикла обучения",
                    измерено = $"запрошено {a.RequestedVocab} и {b.RequestedVocab}, получено {a.ActualVocabSize} и {b.ActualVocabSize}; ни признака, ни исключения",
                    исправлено_и_измерено_повторно = false,
                    почему_не_исправлено = "то же: правка продуктового контракта обучения вне назначенного фактора. Записано кандидатом переноса."
                },
                new
                {
                    дефект = "буква и её знак ударения попадают в разные куски, поэтому один токен не может охватить их вместе ни при каком размере словаря",
                    где = "01.Tokenizer/RegexSplitter.cs строка 17: знак-модификатор не относится к ветви букв; слияния границу куска не пересекают (BpeTokenizer.cs строки 128-133)",
                    измерено = "см. контрольную строку номер четыре в arms.json",
                    исправлено_и_измерено_повторно = false,
                    почему_не_исправлено = "правка разделителя меняет все выученные словари проекта и требует отдельного решения владельца."
                }
            },

            состав_данных = new
            {
                учебных_строк = inv.TrainLineCount,
                учебных_байт = inv.TrainUtf8Bytes,
                учебных_знаков = inv.TrainUnicodeScalars,
                кусков_всего_вхождений = inv.TotalChunkOccurrences,
                различных_кусков = inv.DistinctChunks,
                байт_в_различных_кусках = inv.DistinctChunkBytes,
                максимум_возможных_кругов_обучения = inv.MaxPossibleMergeRounds,
                экзаменационных_строк = inv.ExamStringCount,
                экзаменационных_кусков = inv.ExamChunkOccurrences,
                из_них_виденных_в_обучении = inv.ExamChunksSeenInTrain,
                из_них_незнакомых = inv.ExamChunksUnseenInTrain
            },

            чего_не_измерено = new[]
            {
                "качество нейронной модели: нейронных обновлений ноль по устройству обучаемой единицы",
                "плодовитость на незнакомых словах: незнакомых кусков в экзамене нет вовсе",
                "поведение на больших корпусах: вывод получен на корпусе в несколько сотен байт",
                "причина разницы во времени: один прогон, шум и разогрев не контролировались"
            }
        };
    }

    // ── Writing the raw data ────────────────────────────────────────────────

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static void WriteJson(string path, object value)
    {
        string json = JsonSerializer.Serialize(value, JsonOptions);
        json = json.Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(path, json + "\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
