// The host of experiment P07-PRIMARY-01: "does the difference between a good and a bad
// answer reach the text units that the model sees at all".
//
// What happens here, in human terms.
// 1. We take an untrained text tokenizer (BPE, Byte-Pair Encoding, the merging of
//    byte pairs) and train it once on the string "ab ab ab ab".
// 2. After the training exactly one learned merge appears: the byte pair
//    (97, 98), that is, "a" and "b", is glued into the new identifier 256.
// 3. Then we compare TWO representations of one and the same input of preference
//    training:
//      arm A (diagnostic): the joint tokenization Encode(question+answer);
//      arm B (active):     separate Encode(question) and Encode(answer)
//                                  plus the answer mask, exactly as the product
//                                  DpoExactPairMaterial.CreateBatch does it.
// 4. We look not at "whether the decoded text matched" but at whether there remain
//    any positions at all by which the training could score the answer.
//
// There are no model weights here: not one update, forward pass or generation.
// The real trainable recipient is the merge table of the text tokenizer.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ContinuousLearning.P0701;
using DPO.Models;
using Tokenizer;

namespace P0701Experiment;

// One row of the analysis: which token, which original bytes it covers and what
// these bytes belong to: the question, the answer or both at once.
internal sealed record TokenSpanRow(
    int Позиция,
    int Идентификатор,
    int НачалоБайта,
    int КонецБайта,
    int ДлинаВБайтах,
    string Зона,
    int БайтовОтветаВнутри);

// The result of breaking one token sequence down into the original bytes.
internal sealed record SpanSet(
    List<TokenSpanRow> Строки,
    string ИсточникДлин,
    bool ПокрытыВсеБайты,
    int ПокрытоБайтов);

// One arm on one exam boundary.
internal sealed record ArmRow(
    string Плечо,
    string Описание,
    int[] Идентификаторы,
    int ЧислоТокенов,
    int[] ОцениваемыеПозицииОтвета,
    int ЧислоОцениваемыхПозиций,
    int ЧистыхТокеновОтвета,
    int СмешанныхТокеновНаГранице,
    int БайтовОтветаВСмешанномТокене,
    string ИсточникДлин,
    bool ПокрытыВсеБайты,
    string КруговаяПроверкаТекст,
    bool КруговаяПроверкаСовпала,
    List<TokenSpanRow> РазборПоБайтам);

// The counter of tokenization calls: the budget of the experiment is limited to 20 Encode calls.
internal sealed class EncodeLedger
{
    private readonly List<string> _calls = [];

    public int ЧислоПрямыхВызовов => _calls.Count;
    public IReadOnlyList<string> Вызовы => _calls;

    // Each direct call of Encode goes only through this method, so
    // the counter cannot "lose" a call.
    public List<int> Encode(BpeTokenizer tokenizer, string text, string stage)
    {
        _calls.Add($"{_calls.Count + 1}. {stage}: Encode(\"{text}\")");
        return tokenizer.Encode(text);
    }
}

internal static class Program
{
    // The training text of the tokenizer and the target vocabulary size are from the passport of the experiment.
    private const string TrainText = "ab ab ab ab";
    private const int TargetVocabSize = 257;

    // The material of the preference pair: the question, the good answer, the bad answer.
    private const string Prompt = "a";
    private const string Chosen = "b";
    private const string Rejected = "c";

    // The control pair without the learned merge.
    private const string ControlPrompt = "x";
    private const string ControlResponse = "y";

    // The snapshot of the intent from the card's passport.
    private const string DesignSnapshot = "6e58d068db4de36b82afff49fd8a8f98eba8eb9c";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string _resultRoot = string.Empty;

    private static int Main()
    {
        var watch = Stopwatch.StartNew();
        var hostRoot = AppContext.BaseDirectory;
        // The root of the experiment is fixed by the passport, it is not computed from the current folder.
        var home = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0701";
        _resultRoot = Path.Combine(home, "results/attempt-0001");
        Directory.CreateDirectory(_resultRoot);

        try
        {
            return Run(watch, hostRoot);
        }
        catch (Exception error)
        {
            // A failure is saved as a failure: a nonzero exit code, the text of the error,
            // the stage. Zero accuracy is not substituted for an error.
            Console.Error.WriteLine("P0701: ОТКАЗ — " + error);
            WriteJson("status.json", new Dictionary<string, object?>
            {
                ["execution_status"] = "FAILED",
                ["learning_validity"] = "UNKNOWN",
                ["hypothesis_status"] = "OPEN",
                ["ошибка"] = error.ToString(),
                ["секунд_прогона"] = Math.Round(watch.Elapsed.TotalSeconds, 3)
            });
            return 2;
        }
    }

    private static int Run(Stopwatch watch, string hostRoot)
    {
        var ledger = new EncodeLedger();

        // ── Step 1. The fingerprints of the participating product sources ────────
        // They are taken BEFORE the first call of the experiment's code.
        var sourceFiles = new[]
        {
            "C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs",
            "C:/Projects/llm_mvp_core/01.Tokenizer/RegexSplitter.cs",
            "C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs",
            "C:/Projects/llm_mvp_core/11.DPO/Models/DpoTrainerPairAdmission.cs"
        };
        var sourceHashes = sourceFiles.ToDictionary(p => p, FileSha256);

        // ── Step 2. The independent reference: raw UTF-8 bytes ───────────────────
        // The reference is computed WITHOUT the tokenizer's participation and is saved in a separate
        // file before its consumer appears.
        var gold = new Dictionary<string, object?>
        {
            ["чем_является"] = "независимый эталон: исходные байты UTF-8 и диапазон байтов ответа",
            ["как_получен"] = "Encoding.UTF8.GetBytes по строкам паспорта; разбиватель текста не участвует",
            ["границы"] = new[]
            {
                GoldBoundary("(a,b) — вопрос и хороший ответ", Prompt, Chosen),
                GoldBoundary("(a,c) — вопрос и плохой ответ", Prompt, Rejected),
                GoldBoundary("(x,y) — контроль без выученного слияния", ControlPrompt, ControlResponse)
            },
            ["учебный_текст_разбивателя"] = TrainText,
            ["байты_учебного_текста"] = Encoding.UTF8.GetBytes(TrainText).Select(b => (int)b).ToArray()
        };
        WriteJson("gold-oracle.json", gold);

        // ── Step 3. The state BEFORE the training ────────────────────────────────
        var tokenizer = new BpeTokenizer();
        var untrainedStatePath = Path.Combine(_resultRoot, "tokenizer-untrained-state.json");
        tokenizer.Save(untrainedStatePath);
        var untrainedMerges = ReadMerges(untrainedStatePath);

        // Five tokenization calls on the untrained tokenizer.
        var beforeJointAb = ledger.Encode(tokenizer, Prompt + Chosen, "до обучения, плечо A, граница (a,b)");
        var beforePromptA = ledger.Encode(tokenizer, Prompt, "до обучения, плечо B, вопрос");
        var beforeChosenB = ledger.Encode(tokenizer, Chosen, "до обучения, плечо B, хороший ответ");
        var beforeJointAc = ledger.Encode(tokenizer, Prompt + Rejected, "до обучения, плечо A, граница (a,c)");
        var beforeRejectedC = ledger.Encode(tokenizer, Rejected, "до обучения, плечо B, плохой ответ");

        var promptBytes = Encoding.UTF8.GetByteCount(Prompt);
        var before = new Dictionary<string, object?>
        {
            ["снимок_замысла_из_паспорта"] = DesignSnapshot,
            ["отпечатки_продуктовых_исходников_sha256"] = sourceHashes,
            ["хозяин_опыта_собран_в"] = hostRoot,
            ["разбиватель_до_обучения"] = new Dictionary<string, object?>
            {
                ["размер_словаря"] = tokenizer.VocabSize,
                ["число_слияний"] = untrainedMerges.Count,
                ["отпечаток_состояния_sha256"] = tokenizer.ComputeStateSha256(),
                ["файл_состояния"] = untrainedStatePath,
                ["отпечаток_файла_sha256"] = BpeTokenizer.ComputeArtifactSha256(untrainedStatePath),
                ["пояснение"] = "необученный разбиватель имеет пустой словарь, поэтому расшифровка " +
                                "любого идентификатора даёт пустую строку; разбиение при этом " +
                                "возвращает сырые байты"
            },
            ["границы_до_обучения"] = new[]
            {
                BoundaryBefore(tokenizer, "(a,b)", Prompt, Chosen, beforeJointAb, beforePromptA, beforeChosenB, promptBytes),
                BoundaryBefore(tokenizer, "(a,c)", Prompt, Rejected, beforeJointAc, beforePromptA, beforeRejectedC, promptBytes)
            },
            ["вызовов_Encode_на_этом_этапе"] = ledger.ЧислоПрямыхВызовов
        };
        WriteJson("before.json", before);

        // ── Step 4. Exactly one training of the tokenizer ────────────────────────
        var trainWatch = Stopwatch.StartNew();
        tokenizer.Train(TrainText, TargetVocabSize);
        trainWatch.Stop();

        var trainedStatePath = Path.Combine(_resultRoot, "tokenizer-trained-state.json");
        tokenizer.Save(trainedStatePath);
        var trainedMerges = ReadMerges(trainedStatePath);
        var trainedStateSha = tokenizer.ComputeStateSha256();
        var trainedArtifactSha = BpeTokenizer.ComputeArtifactSha256(trainedStatePath);

        // The fitness of the harness: exactly one merge (97, 98) -> 256 is expected.
        var fixtureValid = trainedMerges.Count == 1 &&
                           trainedMerges[0].A == 97 &&
                           trainedMerges[0].B == 98 &&
                           trainedMerges[0].Result == 256;

        Console.WriteLine("P0701: обучение разбивателя выполнено.");
        Console.WriteLine($"P0701: размер словаря до обучения = 0, после обучения = {tokenizer.VocabSize}.");
        Console.WriteLine($"P0701: число выученных слияний = {trainedMerges.Count}.");
        foreach (var m in trainedMerges)
            Console.WriteLine($"P0701: фактическое слияние: пара байтов ({m.A}, {m.B}) -> идентификатор {m.Result}.");
        Console.WriteLine($"P0701: оснастка годна = {fixtureValid}.");

        var after = new Dictionary<string, object?>
        {
            ["вызовов_Train"] = 1,
            ["секунд_обучения"] = Math.Round(trainWatch.Elapsed.TotalSeconds, 6),
            ["размер_словаря_до"] = 0,
            ["размер_словаря_после"] = tokenizer.VocabSize,
            ["число_слияний_до"] = untrainedMerges.Count,
            ["число_слияний_после"] = trainedMerges.Count,
            ["фактические_слияния"] = trainedMerges
                .Select(m => new Dictionary<string, object?>
                {
                    ["пара_байтов"] = new[] { m.A, m.B },
                    ["что_за_байты"] = $"'{(char)m.A}' и '{(char)m.B}'",
                    ["полученный_идентификатор"] = m.Result
                })
                .ToArray(),
            ["оснастка_годна"] = fixtureValid,
            ["ожидание_паспорта"] = "ровно одно слияние пары байтов (97, 98) -> идентификатор 256",
            ["файл_состояния"] = trainedStatePath,
            ["отпечаток_состояния_sha256"] = trainedStateSha,
            ["отпечаток_файла_sha256"] = trainedArtifactSha,
            ["нейронных_обновлений"] = 0,
            ["прямых_проходов_модели"] = 0,
            ["порождений"] = 0,
            ["состояние_оптимизатора"] = "не применяется: веса модели в этом опыте не создаются и не меняются",
            ["состояние_генератора_случайных_чисел"] = "не применяется: обучение слияний полностью детерминировано, " +
                                                        "случайность в этом пути не используется"
        };
        WriteJson("after.json", after);

        File.WriteAllText(
            Path.Combine(_resultRoot, "optimizer-and-rng-not-applicable.txt"),
            "Состояние оптимизатора: не применяется.\n" +
            "Причина: в этом опыте не создаётся и не обучается ни одна нейронная модель; " +
            "обучается таблица слияний разбивателя текста, у неё нет оптимизатора.\n\n" +
            "Состояние генератора случайных чисел: не применяется.\n" +
            "Причина: обучение слияний детерминировано (подсчёт частот пар и выбор самой частой пары); " +
            "случайные числа в этом пути не используются.\n\n" +
            "Выдуманные значения вместо этих двух полей не записаны намеренно.\n",
            new UTF8Encoding(false));

        if (!fixtureValid)
        {
            // An unfit harness is a final outcome. Another corpus is not searched for.
            WriteJson("status.json", new Dictionary<string, object?>
            {
                ["execution_status"] = "PARTIAL",
                ["learning_validity"] = "INVALID_UNQUALIFIED_BEFORE",
                ["hypothesis_status"] = "OPEN",
                ["причина"] = "обучение не создало ожидаемое единственное слияние (97, 98) -> 256; " +
                              "по паспорту это конечный итог «негодная оснастка», подбор другого корпуса запрещён",
                ["фактические_слияния"] = trainedMerges.Select(m => new[] { m.A, m.B, m.Result }).ToArray(),
                ["вызовов_Encode_прямых"] = ledger.ЧислоПрямыхВызовов,
                ["секунд_прогона"] = Math.Round(watch.Elapsed.TotalSeconds, 3)
            });
            Console.Error.WriteLine("P0701: негодная оснастка — остановка по паспорту.");
            return 5;
        }

        // ── Step 5. After the training: arm A and the analysis of arm B ──────────
        var jointAb = ledger.Encode(tokenizer, Prompt + Chosen, "после обучения, плечо A, граница (a,b)");
        var promptA = ledger.Encode(tokenizer, Prompt, "после обучения, плечо B (сверка), вопрос");
        var chosenB = ledger.Encode(tokenizer, Chosen, "после обучения, плечо B (сверка), хороший ответ");
        var jointAc = ledger.Encode(tokenizer, Prompt + Rejected, "после обучения, плечо A, граница (a,c)");
        var rejectedC = ledger.Encode(tokenizer, Rejected, "после обучения, плечо B (сверка), плохой ответ");

        // ── Step 6. Exactly one exact materialisation through the product entry ──
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            Prompt, Chosen, Rejected,
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.DeterministicGenerator,
            "P0701-experiment");

        var batch = P0701ExactMaterialBridge.CreateBatch(
            tokenizer, Prompt, Chosen, Rejected, admitted.Admission);

        // Inside the product CreateBatch the tokenization is called three times,
        // once each for the question, the good answer and the bad answer
        // (11.DPO/Models/DpoExactPairMaterial.cs, lines 72-74 and EncodeSegment).
        const int internalEncodeCalls = 3;

        // ── Step 7. The control without the learned merge ────────────────────────
        var controlJoint = ledger.Encode(tokenizer, ControlPrompt + ControlResponse, "контроль, плечо A, (x,y)");
        var controlPrompt = ledger.Encode(tokenizer, ControlPrompt, "контроль, плечо B, вопрос");
        var controlResponse = ledger.Encode(tokenizer, ControlResponse, "контроль, плечо B, ответ");

        // ── Step 8. The measurements ─────────────────────────────────────────────
        var chosenIds = TakePrefix(batch.ChosenIds.Data, batch.ExactMaterial!.ChosenLength);
        var rejectedIds = TakePrefix(batch.RejectedIds.Data, batch.ExactMaterial!.RejectedLength);
        var chosenRespMask = TakePrefixFloat(batch.ChosenResponseMask!.Data, batch.ExactMaterial!.ChosenLength);
        var rejectedRespMask = TakePrefixFloat(batch.RejectedResponseMask!.Data, batch.ExactMaterial!.RejectedLength);

        var boundaryAb = Boundary(
            tokenizer, "(a,b) — вопрос «a» и хороший ответ «b»", Prompt, Chosen,
            jointAb, chosenIds, chosenRespMask, promptA, chosenB);
        var boundaryAc = Boundary(
            tokenizer, "(a,c) — вопрос «a» и плохой ответ «c»", Prompt, Rejected,
            jointAc, rejectedIds, rejectedRespMask, promptA, rejectedC);
        var boundaryControl = ControlBoundary(
            tokenizer, "(x,y) — контроль без выученного слияния",
            ControlPrompt, ControlResponse, controlJoint, controlPrompt, controlResponse);

        var arms = new Dictionary<string, object?>
        {
            ["что_сравнивается"] =
                "плечо A — диагностическое совместное разбиение Encode(вопрос+ответ); " +
                "плечо B — действующая точная политика: раздельные Encode(вопрос), Encode(ответ) " +
                "и маска ответа, как её строит продуктовый DpoExactPairMaterial.CreateBatch",
            ["материал_пары_из_продуктового_входа"] = new Dictionary<string, object?>
            {
                ["версия_материала"] = batch.MaterialVersion,
                ["длина_вопроса_в_токенах"] = batch.ExactMaterial!.PromptLength,
                ["длина_хорошей_стороны_в_токенах"] = batch.ExactMaterial!.ChosenLength,
                ["длина_плохой_стороны_в_токенах"] = batch.ExactMaterial!.RejectedLength,
                ["длина_последовательности"] = batch.ExactMaterial!.SequenceLength,
                ["отпечаток_материала_sha256"] = batch.ExactMaterial!.DigestSha256,
                ["отпечаток_разбивателя_в_материале_sha256"] = batch.ExactMaterial!.TokenizerSha256,
                ["отпечаток_разбивателя_совпал_с_сохранённым"] =
                    batch.ExactMaterial!.TokenizerSha256 == trainedStateSha,
                ["размер_словаря_в_материале"] = batch.ExactMaterial!.TokenizerVocabSize
            },
            ["границы"] = new[] { boundaryAb, boundaryAc, boundaryControl }
        };
        WriteJson("arms.json", arms);

        // ── Step 9. The summary metrics ──────────────────────────────────────────
        var directCalls = ledger.ЧислоПрямыхВызовов;
        var totalCalls = directCalls + internalEncodeCalls;

        var metrics = new Dictionary<string, object?>
        {
            ["показатель"] = "чистые цели ответа и оцениваемые позиции на двух экзаменационных границах",
            ["ключевая_мысль"] =
                "совпавшие расшифрованные байты не означают одинаковые оцениваемые позиции",
            ["строки"] = new[] { boundaryAb, boundaryAc, boundaryControl }
                .Select(b => new Dictionary<string, object?>
                {
                    ["граница"] = b["граница"],
                    ["A_токенов"] = ((ArmRow)b["плечо_A"]!).ЧислоТокенов,
                    ["B_токенов"] = ((ArmRow)b["плечо_B"]!).ЧислоТокенов,
                    ["A_оцениваемых_позиций_ответа"] = ((ArmRow)b["плечо_A"]!).ЧислоОцениваемыхПозиций,
                    ["B_оцениваемых_позиций_ответа"] = ((ArmRow)b["плечо_B"]!).ЧислоОцениваемыхПозиций,
                    ["A_чистых_токенов_ответа"] = ((ArmRow)b["плечо_A"]!).ЧистыхТокеновОтвета,
                    ["B_чистых_токенов_ответа"] = ((ArmRow)b["плечо_B"]!).ЧистыхТокеновОтвета,
                    ["исчезнувших_чистых_целей_ответа_в_A"] = b["исчезнувших_чистых_целей_ответа_в_A"],
                    ["A_смешанных_токенов"] = ((ArmRow)b["плечо_A"]!).СмешанныхТокеновНаГранице,
                    ["B_смешанных_токенов"] = ((ArmRow)b["плечо_B"]!).СмешанныхТокеновНаГранице,
                    ["A_байтов_ответа_в_смешанном_токене"] = ((ArmRow)b["плечо_A"]!).БайтовОтветаВСмешанномТокене,
                    ["B_байтов_ответа_в_смешанном_токене"] = ((ArmRow)b["плечо_B"]!).БайтовОтветаВСмешанномТокене,
                    ["последовательности_плеч_совпали"] = b["последовательности_плеч_совпали"],
                    ["круговая_проверка_A"] = ((ArmRow)b["плечо_A"]!).КруговаяПроверкаСовпала,
                    ["круговая_проверка_B"] = ((ArmRow)b["плечо_B"]!).КруговаяПроверкаСовпала
                })
                .ToArray(),
            ["бюджет"] = new Dictionary<string, object?>
            {
                ["вызовов_Train_план"] = 1,
                ["вызовов_Train_факт"] = 1,
                ["точных_материализаций_план"] = 1,
                ["точных_материализаций_факт"] = 1,
                ["вызовов_Encode_предел"] = 20,
                ["вызовов_Encode_прямых_факт"] = directCalls,
                ["вызовов_Encode_внутри_продуктового_кода"] = internalEncodeCalls,
                ["вызовов_Encode_всего_факт"] = totalCalls,
                ["как_посчитаны_внутренние"] =
                    "по исходнику 11.DPO/Models/DpoExactPairMaterial.cs: CreateBatch вызывает " +
                    "EncodeSegment три раза (вопрос, хороший ответ, плохой ответ), каждый из них " +
                    "делает ровно один Encode; перехватить их во время прогона нельзя, метод не виртуальный",
                ["превышения"] = totalCalls > 20
                    ? new[] { $"вызовов Encode {totalCalls} при пределе 20" }
                    : Array.Empty<string>(),
                ["перечень_прямых_вызовов"] = ledger.Вызовы.ToArray(),
                ["нейронных_обновлений"] = 0,
                ["прямых_проходов"] = 0,
                ["порождений"] = 0
            }
        };
        WriteJson("metrics.json", metrics);

        // ── Step 10. The final status ────────────────────────────────────────────
        var armA_ab = (ArmRow)boundaryAb["плечо_A"]!;
        var armB_ab = (ArmRow)boundaryAb["плечо_B"]!;
        var controlOk = (bool)boundaryControl["последовательности_плеч_совпали"]!;

        // The hypothesis is confirmed if on at least one boundary the joint
        // tokenization loses a clean answer target that the active policy
        // keeps, while the decoded text is the same in both arms.
        var hypothesisSupported =
            armA_ab.ЧистыхТокеновОтвета < armB_ab.ЧистыхТокеновОтвета &&
            armA_ab.КруговаяПроверкаСовпала && armB_ab.КруговаяПроверкаСовпала &&
            armA_ab.КруговаяПроверкаТекст == armB_ab.КруговаяПроверкаТекст &&
            controlOk;

        watch.Stop();
        WriteJson("status.json", new Dictionary<string, object?>
        {
            ["execution_status"] = "COMPLETED",
            ["learning_validity"] = "VALID_FOR_NAMED_UNIT",
            ["обучаемая_единица"] = "таблица слияний разбивателя текста (BPE merge table) в BpeTokenizer",
            ["before_after_сырьё"] = new Dictionary<string, object?>
            {
                ["до"] = "словарь 0 идентификаторов, слияний 0 (results/attempt-0001/before.json и tokenizer-untrained-state.json)",
                ["после"] = $"словарь {tokenizer.VocabSize} идентификаторов, слияний {trainedMerges.Count}: " +
                            $"({trainedMerges[0].A}, {trainedMerges[0].B}) -> {trainedMerges[0].Result} " +
                            "(results/attempt-0001/after.json и tokenizer-trained-state.json)"
            },
            ["hypothesis_status"] = hypothesisSupported
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            ["показатель_гипотезы"] =
                "число чистых целей ответа и оцениваемых позиций ответа на границе (a,b) при одинаковой круговой проверке",
            ["контроль_пройден"] = controlOk,
            ["секунд_прогона"] = Math.Round(watch.Elapsed.TotalSeconds, 3),
            ["вызовов_Encode_всего"] = totalCalls,
            ["дверь_разрешения_на_изменение_весов"] =
                "не задействована: веса не меняются; проверка этой двери в данном опыте не выполнялась"
        });

        Console.WriteLine($"P0701: измерения завершены за {watch.Elapsed.TotalSeconds:F3} с; " +
                          $"вызовов Encode всего {totalCalls} из 20.");
        Console.WriteLine($"P0701: граница (a,b): плечо A — токенов {armA_ab.ЧислоТокенов}, " +
                          $"чистых целей ответа {armA_ab.ЧистыхТокеновОтвета}; " +
                          $"плечо B — токенов {armB_ab.ЧислоТокенов}, " +
                          $"оцениваемых позиций ответа {armB_ab.ЧислоОцениваемыхПозиций}.");
        Console.WriteLine($"P0701: контроль (x,y) совпал = {controlOk}.");
        return 0;
    }

    // ── Auxiliary parts ──────────────────────────────────────────────────────────

    private static Dictionary<string, object?> GoldBoundary(string name, string prompt, string response)
    {
        var promptBytes = Encoding.UTF8.GetBytes(prompt);
        var responseBytes = Encoding.UTF8.GetBytes(response);
        return new Dictionary<string, object?>
        {
            ["граница"] = name,
            ["вопрос"] = prompt,
            ["ответ"] = response,
            ["байты_вопроса"] = promptBytes.Select(b => (int)b).ToArray(),
            ["байты_ответа"] = responseBytes.Select(b => (int)b).ToArray(),
            ["число_байтов_вопроса"] = promptBytes.Length,
            ["число_байтов_ответа"] = responseBytes.Length,
            ["диапазон_байтов_ответа"] = new[] { promptBytes.Length, promptBytes.Length + responseBytes.Length }
        };
    }

    private static Dictionary<string, object?> BoundaryBefore(
        BpeTokenizer tokenizer, string name, string prompt, string response,
        List<int> joint, List<int> promptIds, List<int> responseIds, int promptByteCount)
    {
        var total = Encoding.UTF8.GetByteCount(prompt + response);
        var armA = BuildArm(tokenizer, "A", "совместное разбиение Encode(вопрос+ответ)",
            joint, null, promptByteCount, total, prompt + response);
        var combined = promptIds.Concat(responseIds).ToList();
        var mask = promptIds.Select(_ => 0f).Concat(responseIds.Select(_ => 1f)).ToArray();
        var armB = BuildArm(tokenizer, "B", "раздельные Encode(вопрос) и Encode(ответ)",
            combined, mask, promptByteCount, total, prompt + response);
        return new Dictionary<string, object?>
        {
            ["граница"] = name,
            ["плечо_A"] = armA,
            ["плечо_B"] = armB,
            ["последовательности_плеч_совпали"] = armA.Идентификаторы.SequenceEqual(armB.Идентификаторы),
            ["исчезнувших_чистых_целей_ответа_в_A"] =
                Math.Max(0, armB.ЧистыхТокеновОтвета - armA.ЧистыхТокеновОтвета)
        };
    }

    private static Dictionary<string, object?> Boundary(
        BpeTokenizer tokenizer, string name, string prompt, string response,
        List<int> joint, int[] productIds, float[] productResponseMask,
        List<int> checkPromptIds, List<int> checkResponseIds)
    {
        var promptByteCount = Encoding.UTF8.GetByteCount(prompt);
        var total = Encoding.UTF8.GetByteCount(prompt + response);
        var armA = BuildArm(tokenizer, "A", "диагностическое совместное разбиение Encode(вопрос+ответ)",
            joint, null, promptByteCount, total, prompt + response);
        var armB = BuildArm(tokenizer, "B",
            "действующая точная политика: раздельные Encode(вопрос) и Encode(ответ) плюс маска ответа " +
            "из продуктового DpoExactPairMaterial.CreateBatch",
            productIds.ToList(), productResponseMask, promptByteCount, total, prompt + response);
        var expected = checkPromptIds.Concat(checkResponseIds).ToArray();
        return new Dictionary<string, object?>
        {
            ["граница"] = name,
            ["плечо_A"] = armA,
            ["плечо_B"] = armB,
            ["последовательности_плеч_совпали"] = armA.Идентификаторы.SequenceEqual(armB.Идентификаторы),
            ["исчезнувших_чистых_целей_ответа_в_A"] =
                Math.Max(0, armB.ЧистыхТокеновОтвета - armA.ЧистыхТокеновОтвета),
            ["сверка_плеча_B_с_прямым_раздельным_разбиением"] = expected.SequenceEqual(productIds),
            ["прямое_раздельное_разбиение"] = expected
        };
    }

    private static Dictionary<string, object?> ControlBoundary(
        BpeTokenizer tokenizer, string name, string prompt, string response,
        List<int> joint, List<int> promptIds, List<int> responseIds)
    {
        var promptByteCount = Encoding.UTF8.GetByteCount(prompt);
        var total = Encoding.UTF8.GetByteCount(prompt + response);
        var armA = BuildArm(tokenizer, "A", "совместное разбиение Encode(вопрос+ответ), контроль",
            joint, null, promptByteCount, total, prompt + response);
        var combined = promptIds.Concat(responseIds).ToList();
        var mask = promptIds.Select(_ => 0f).Concat(responseIds.Select(_ => 1f)).ToArray();
        var armB = BuildArm(tokenizer, "B", "раздельные Encode(вопрос) и Encode(ответ), контроль",
            combined, mask, promptByteCount, total, prompt + response);
        return new Dictionary<string, object?>
        {
            ["граница"] = name,
            ["плечо_A"] = armA,
            ["плечо_B"] = armB,
            ["последовательности_плеч_совпали"] = armA.Идентификаторы.SequenceEqual(armB.Идентификаторы),
            ["исчезнувших_чистых_целей_ответа_в_A"] =
                Math.Max(0, armB.ЧистыхТокеновОтвета - armA.ЧистыхТокеновОтвета),
            ["диапазон_ответа_верен_в_обоих_плечах"] =
                armA.РазборПоБайтам.Any(r => r.Зона == "целиком внутри ответа") &&
                armB.РазборПоБайтам.Any(r => r.Зона == "целиком внутри ответа")
        };
    }

    // Builds the description of one arm: the tokens, the breakdown by bytes and the scored positions.
    private static ArmRow BuildArm(
        BpeTokenizer tokenizer, string arm, string description,
        List<int> ids, float[]? responseMask, int promptByteCount, int totalByteCount, string jointText)
    {
        var spans = BuildSpans(tokenizer, ids, promptByteCount, totalByteCount);
        // For arm B the scored positions are taken from the real answer mask.
        // The diagnostic arm A has no mask: only tokens that consist
        // entirely of the answer's bytes can be scored.
        var scored = responseMask is not null
            ? Enumerable.Range(0, responseMask.Length).Where(i => responseMask[i] == 1f).ToArray()
            : spans.Строки.Where(r => r.Зона == "целиком внутри ответа").Select(r => r.Позиция).ToArray();
        var roundTrip = tokenizer.Decode(ids.ToList());
        return new ArmRow(
            arm, description,
            ids.ToArray(), ids.Count,
            scored, scored.Length,
            spans.Строки.Count(r => r.Зона == "целиком внутри ответа"),
            spans.Строки.Count(r => r.Зона == "пересекает границу вопрос/ответ"),
            spans.Строки.Where(r => r.Зона == "пересекает границу вопрос/ответ").Sum(r => r.БайтовОтветаВнутри),
            spans.ИсточникДлин, spans.ПокрытыВсеБайты,
            roundTrip, string.Equals(roundTrip, jointText, StringComparison.Ordinal),
            spans.Строки);
    }

    // Breaks a token sequence down into the original bytes and determines
    // what each token belongs to: the question, the answer or both at once.
    private static SpanSet BuildSpans(
        BpeTokenizer tokenizer, IReadOnlyList<int> ids, int promptByteCount, int totalByteCount)
    {
        var rows = new List<TokenSpanRow>();
        var usedVocab = false;
        var usedRawRule = false;
        var cursor = 0;
        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            var text = tokenizer.Decode([id]);
            var length = Encoding.UTF8.GetByteCount(text);
            if (length > 0)
            {
                usedVocab = true;
            }
            else if (id is >= 0 and < 256)
            {
                // The empty vocabulary of an untrained tokenizer does not know the identifiers.
                // By the construction of BPE the identifiers 0..255 are exactly one original byte each.
                length = 1;
                usedRawRule = true;
            }
            else
            {
                throw new InvalidOperationException($"Длина токена {id} в байтах не определена.");
            }

            var start = cursor;
            var end = cursor + length;
            cursor = end;

            string zone;
            int responseBytesInside;
            if (end <= promptByteCount) { zone = "целиком внутри вопроса"; responseBytesInside = 0; }
            else if (start >= promptByteCount) { zone = "целиком внутри ответа"; responseBytesInside = length; }
            else { zone = "пересекает границу вопрос/ответ"; responseBytesInside = end - promptByteCount; }

            rows.Add(new TokenSpanRow(i, id, start, end, length, zone, responseBytesInside));
        }

        var source = (usedVocab, usedRawRule) switch
        {
            (true, false) => "словарь разбивателя: длина каждого токена получена через Decode",
            (false, true) => "словарь пуст (разбиватель не обучен): идентификаторы 0..255 считаются одним байтом",
            (true, true) => "смешанный источник длин: часть токенов из словаря, часть по правилу «0..255 = один байт»",
            _ => "последовательность пуста"
        };
        return new SpanSet(rows, source, cursor == totalByteCount, cursor);
    }

    // The token identifiers are stored in the tensor as real numbers;
    // here the significant part of the sequence is taken and returned as integers.
    private static int[] TakePrefix(float[] data, int count)
        => data.Take(count).Select(v => (int)v).ToArray();

    // The answer mask stays real-valued: its values are compared with 1.
    private static float[] TakePrefixFloat(float[] data, int count)
        => data.Take(count).ToArray();

    private sealed record MergeRow(int A, int B, int Result);

    private static List<MergeRow> ReadMerges(string statePath)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(statePath));
        if (!document.RootElement.TryGetProperty("Merges", out var merges)) return [];
        return merges.EnumerateArray()
            .Select(m => new MergeRow(
                m.GetProperty("A").GetInt32(),
                m.GetProperty("B").GetInt32(),
                m.GetProperty("Result").GetInt32()))
            .ToList();
    }

    private static string FileSha256(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static void WriteJson(string name, object payload)
    {
        var text = JsonSerializer.Serialize(payload, JsonOptions).Replace("\r\n", "\n");
        File.WriteAllText(Path.Combine(_resultRoot, name), text + "\n", new UTF8Encoding(false));
    }
}
