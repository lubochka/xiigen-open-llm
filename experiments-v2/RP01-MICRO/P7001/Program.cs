// Experiment P70-PRIMARY-01, subcase P70.1, check profile D08 (the training topic is orchestration).
//
// What is checked in human terms. The product converter of a pair
// 42.ProjectWikiDomain/WikiTraceAggregatorTrainingPipeline.cs, the method ToDpoMetricPair
// (lines 112-140), assembles the training input only from the type of the error (RejectedType).
// The fields of the pair itself, the source trace A, the right answer Chosen and the rejected
// answer Rejected (the record WikiTraceAggregatorDpoPair, ProjectWikiDomainModels.cs:1471-1481),
// are not read a single time. Therefore two analyses with one type of error but different
// guilty owners give a byte-for-byte identical training input and both identical
// answers: the distinguishing information is lost before the training.
//
// One A/B factor. Arm A is the present form of the converter (only the type of the error).
// Arm B is the same form; the source fields of the pair are restored into the same fields of the template:
// into the request field trace A (the owner, the error in the canonical order), into the field
// of the right answer Chosen, into the field of the rejected one Rejected. Everything else
// is the same: the same skeleton, the same markers of correctness, the same order, the same
// word-piece vocabulary of 320, the same budget.
//
// The learner is the native trained nearest-neighbour unit
// 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, the parameters of the passport:
// the width of the vector 64, the number of neighbours 1, the threshold of confidence 0. There are no
// neural gradients here: the memory of the unit is trained (the word-piece vocabulary + the neighbour index
// + the mapping of answers). This is how it is called in the report.
//
// The relaxation of the card for a small host of an experiment is in force: throw,
// try/catch, void, simple data records and an own journal format are permitted here. The product code
// is not changed by a single line.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Tokenizer;

namespace P7001;

// The source pair of the analysis: exactly those fields of the product record that the experiment needs.
internal sealed record SourcePair(
    string PairId,
    string Owner,
    string Error,
    string A,
    string Chosen,
    string Rejected,
    string RejectedType);

// The result of the converter: the same form as that of the product ProjectWikiDpoMetricPair
// (the identifier of the pair, the request, the right answer, the rejected answer).
internal sealed record MetricPair(
    string PairId,
    string Prompt,
    string Chosen,
    string Rejected);

// One observation of an output: what was asked, what was answered, with which confidence.
internal sealed class Observation
{
    public string Группа { get; set; }
    public string Плечо { get; set; }
    public string ИдентификаторПары { get; set; }
    public string Владелец { get; set; }
    public string ТипОшибки { get; set; }
    public string УчебныйВход { get; set; }
    public string Эталон { get; set; }
    public string ФактическийОтвет { get; set; }
    public bool Верно { get; set; }
    public double Уверенность { get; set; }
    public string БлижайшийУрок { get; set; }
    public bool ВходСовпалСУчебным { get; set; }
    public string КодОтказа { get; set; }
    public string ТекстОтказа { get; set; }
}

// The readings of one arm.
internal sealed class ArmReadout
{
    public string Плечо { get; set; }
    public string Пояснение { get; set; }
    public List<MetricPair> УчебныеПары { get; set; } = new();
    public List<string> УчебныеВходыПобайтово { get; set; } = new();
    public List<string> УчебныеОтветы { get; set; } = new();
    public int РазличимыхУчебныхВходов { get; set; }
    public int РазличимыхВекторов { get; set; }
    public int РазличимыхНомеровКусочков { get; set; }
    public int ЗанятыхЯчеекТокеннойПоловины { get; set; }
    public int ЯчеекСКоллизией { get; set; }
    public int МаксимальнаяГлубинаКоллизии { get; set; }
    public int ШиринаТокеннойПоловины { get; set; }
    public int ЭталонВстречаетсяВоВходе { get; set; }
    public bool ОбучениеУдалось { get; set; }
    public string КодОтказаОбучения { get; set; }
    public object Паспорт { get; set; }
    public double ВремяОбученияМс { get; set; }
    public long ВыделеноБайтПриОбучении { get; set; }
    public int ВерноПроверкаОбучения { get; set; }
    public int ВерноЭкзамен { get; set; }
    public int ЭкзаменВходовСовпалоСУчебными { get; set; }
    public Dictionary<string, int> ОтказыПоКодам { get; set; } = new();
}

internal static class Program
{
    // The single form of writing the results: Cyrillic does not turn into \uXXXX.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // "The confidence is not measured" is written as NaN and is not replaced by a zero,
        // so writing such values is permitted explicitly.
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
    };

    // How many times the preference marker is repeated in the template of the product.
    private const int PreferenceTokenCount = 1;

    // The parameters of the model from passport P70-PRIMARY-01.
    private const int VectorDimensions = 64;
    private const int K = 1;
    private const double ConfidenceFloor = 0.0;
    private const int BpeVocabSize = 320;

    private static int Main(string[] args)
    {
        // The directory of the readings is passed by the launch script.
        var r = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "results", "attempt-0001");
        Directory.CreateDirectory(r);

        var стадия = "начало";
        var всегоВызововВыдачи = 0;
        var холодныхНаблюдений = 0;
        var сверхБюджета = new List<string>();
        var ошибки = new List<string>();

        var процесс = Process.GetCurrentProcess();
        var часы = Stopwatch.StartNew();
        var процессорноеДо = процесс.TotalProcessorTime;
        var выделеноДо = GC.GetTotalAllocatedBytes(precise: false);

        var наблюдения = new List<Observation>();
        ArmReadout плечоA = null;
        ArmReadout плечоB = null;
        object отрицательныйКонтроль = null;
        object отпечатки = null;
        object холодная = null;

        try
        {
            // ---------- The fingerprints of the sources computed in the run itself ----------
            стадия = "отпечатки исходников";
            var корень = ВычислитьКореньРепозитория();
            var путьПреобразователя = Path.Combine(корень, "42.ProjectWikiDomain", "WikiTraceAggregatorTrainingPipeline.cs");
            var путьЕдиницы = Path.Combine(корень, "21.AgentInfrastructure", "Logical", "KnnLogicalUnit.cs");
            var путьПолитики = Path.Combine(корень, "21.AgentInfrastructure", "Logical", "IKnnAnswerSnapshot.cs");
            var путьЗаписи = Path.Combine(корень, "42.ProjectWikiDomain", "ProjectWikiDomainModels.cs");

            отпечатки = new
            {
                корень_репозитория = корень,
                преобразователь_пары = new { путь = путьПреобразователя, sha256 = Sha256Файла(путьПреобразователя) },
                обучаемая_единица = new { путь = путьЕдиницы, sha256 = Sha256Файла(путьЕдиницы) },
                политика_владения_ответом = new { путь = путьПолитики, sha256 = Sha256Файла(путьПолитики) },
                запись_пары = new { путь = путьЗаписи, sha256 = Sha256Файла(путьЗаписи) },
                ограничение_воспроизводимости =
                    "На момент прогона файлы 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs и " +
                    "IKnnAnswerSnapshot.cs имеют НЕзакоммиченные правки параллельной сессии. " +
                    "Отпечатки выше относятся к фактическим байтам рабочего дерева, а не к байтам какого-либо коммита. " +
                    "Повторить прогон на тех же байтах можно только из того же рабочего дерева.",
                второе_ограничение_воспроизводимости =
                    "06.VectorSearch/HnswIndex.cs:41 держит статический незасеянный генератор случайных чисел " +
                    "(private static readonly Random _rng = new()). Он общий для всех указателей соседей в процессе, " +
                    "поэтому уровни узлов графа соседей и, при одинаковых векторах, выбор соседа-победителя " +
                    "не воспроизводимы между прогонами и зависят от порядка добавления в обоих плечах."
            };
            Console.WriteLine("[шаг] отпечатки исходников посчитаны");

            // ---------- The data of the passport ----------
            стадия = "сборка данных";
            var train = СобратьTrain();
            var exam = СобратьExam();
            Console.WriteLine($"[шаг] уроков {train.Count}, экзаменационных предъявлений {exam.Count}");

            // ---------- The cold group: there is no trained instance at all ----------
            // The training is a static factory. An empty set of lessons refuses by the code
            // TRAINING_EXAMPLES_REQUIRED, so an "answer before training" does not exist
            // physically. These are 4 named refusals and NOT "zero right answers":
            // the statements are different and must not be mixed.
            стадия = "холодная группа";
            var холодныеОтказы = new List<object>();
            foreach (var пара in train)
            {
                var пусто = new List<LogicalKnnTrainingExample<string, string>>();
                var холодно = KnnLogicalUnit<string, string>.Train(
                    "p7001-cold",
                    "wiki-trace-remediation",
                    "orchestration",
                    пусто,
                    вход => вход,
                    VectorDimensions,
                    K,
                    ConfidenceFloor);

                холодныхНаблюдений++;
                холодныеОтказы.Add(new
                {
                    идентификатор_пары = пара.PairId,
                    обучённый_экземпляр_существует = холодно.IsSuccess,
                    код_отказа = холодно.IsSuccess ? null : холодно.ErrorCode,
                    текст_отказа = холодно.IsSuccess ? null : холодно.ErrorMessage
                });

                наблюдения.Add(new Observation
                {
                    Группа = "холодная",
                    Плечо = "нет обученного экземпляра",
                    ИдентификаторПары = пара.PairId,
                    Владелец = пара.Owner,
                    ТипОшибки = пара.Error,
                    УчебныйВход = "не предъявлялся: обученного экземпляра не существует",
                    Эталон = пара.Chosen,
                    ФактическийОтвет = "ОТВЕТА НЕТ",
                    Верно = false,
                    Уверенность = double.NaN,
                    БлижайшийУрок = null,
                    ВходСовпалСУчебным = false,
                    КодОтказа = холодно.IsSuccess ? null : холодно.ErrorCode,
                    ТекстОтказа = холодно.IsSuccess ? null : холодно.ErrorMessage
                });
            }

            холодная = new
            {
                что_это = "состояние до обучения: обученного экземпляра не существует (NO_TRAINED_UNIT)",
                наблюдений = холодныхНаблюдений,
                вызовов_выдачи = 0,
                отказы = холодныеОтказы,
                предупреждение = "Это НЕ нулевая точность обученной единицы, а отсутствие единицы."
            };
            Console.WriteLine($"[шаг] холодная группа: {холодныхНаблюдений} именованных отказа, вызовов выдачи 0");

            // ---------- Arm A: the present loss of the context ----------
            стадия = "плечо A";
            плечоA = ВыполнитьПлечо(
                "A",
                "нынешний преобразователь: в учебный вход попадает только тип ошибки",
                train,
                exam,
                ПреобразоватьПлечоA,
                наблюдения,
                ref всегоВызововВыдачи);

            // ---------- Arm B: the repair ----------
            стадия = "плечо B";
            плечоB = ВыполнитьПлечо(
                "B",
                "та же форма, в те же поля восстановлены исходные поля пары (трасса A, Chosen, Rejected)",
                train,
                exam,
                ПреобразоватьПлечоB,
                наблюдения,
                ref всегоВызововВыдачи);

            // ---------- The negative control ----------
            // One and the same input that does not contain the owner token at all is given to both
            // arms. If the gain of arm B is caused exactly by the presence of the owner, on such
            // an input the arms must answer identically. These are 2 output calls ABOVE the budget
            // of the card (20); they are permitted by the work order of the parent as the obligatory control 5
            // and are recorded separately and not dissolved in the main result.
            стадия = "отрицательный контроль";
            var безВладельца =
                "CODE_TRACE_DPO DEFECT_TYPE_MISSING_RULE choose complete source grounded trace aggregation " +
                "reject failed trace aggregation. Primary gate failed units remediation stop decision.";

            var ответA = Спросить(плечоAЕдиница, безВладельца);
            var ответB = Спросить(плечоBЕдиница, безВладельца);
            всегоВызововВыдачи += 2;
            сверхБюджета.Add("отрицательный контроль: 2 вызова выдачи сверх 20 (обязательный контроль 5 наряда родителя)");

            наблюдения.Add(СделатьНаблюдение("отрицательный контроль", "A", "нет-владельца", "нет", "missing_rule", безВладельца, "сравнение плеч, эталона нет", ответA, плечоA.УчебныеВходыПобайтово));
            наблюдения.Add(СделатьНаблюдение("отрицательный контроль", "B", "нет-владельца", "нет", "missing_rule", безВладельца, "сравнение плеч, эталона нет", ответB, плечоB.УчебныеВходыПобайтово));

            отрицательныйКонтроль = new
            {
                что_проверяет =
                    "Вход без токена владельца подан в оба плеча. Ответы обязаны совпасть, иначе разницу " +
                    "между плечами нельзя приписать восстановленному владельцу.",
                вход_побайтово = безВладельца,
                содержит_токен_владельца = безВладельца.Contains("owner=", StringComparison.Ordinal)
                                           || безВладельца.Contains("parser", StringComparison.Ordinal)
                                           || безВладельца.Contains("verifier", StringComparison.Ordinal),
                ответ_плеча_A = ОписатьОтвет(ответA),
                ответ_плеча_B = ОписатьОтвет(ответB),
                ответы_совпали = СравнитьОтветы(ответA, ответB),
                оговорка =
                    "Этот вход побайтово совпадает с учебным входом плеча A для типа missing_rule, " +
                    "потому что плечо A вообще не кладёт владельца в учебный вход. Для плеча A это повтор " +
                    "учебной строки, для плеча B — новая строка. Контроль отвечает только на вопрос " +
                    "«совпадают ли плечи, когда владельца в запросе нет», и не доказывает ничего больше.",
                вызовов_сверх_бюджета = 2
            };
            Console.WriteLine($"[шаг] отрицательный контроль: ответы совпали = {СравнитьОтветы(ответA, ответB)}");

            стадия = "запись показаний";
        }
        catch (Exception ex)
        {
            // A failure of a stage is saved as a failure of the stage and is not turned into a zero accuracy.
            ошибки.Add($"стадия '{стадия}': {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine($"ЭТАП НЕ ЗАВЕРШЁН на стадии '{стадия}': {ex.Message}");
        }

        часы.Stop();
        var процессорноеПосле = процесс.TotalProcessorTime;
        var выделеноПосле = GC.GetTotalAllocatedBytes(precise: false);
        процесс.Refresh();

        // ---------- The resources ----------
        var ресурсы = new
        {
            время_стены_мс = Math.Round(часы.Elapsed.TotalMilliseconds, 3),
            процессорное_время_мс = Math.Round((процессорноеПосле - процессорноеДо).TotalMilliseconds, 3),
            выделено_байт_всего = выделеноПосле - выделеноДо,
            пик_рабочего_набора_байт = процесс.PeakWorkingSet64,
            оговорка = "Одна короткая панель, один прогон. Разницу времени между плечами причиной не объявляю: " +
                       "первое плечо платит за прогрев среды выполнения, отдельного контроля на это нет."
        };

        // ---------- The budget ----------
        var бюджет = new
        {
            по_паспорту_уроков = 8,
            фактически_уроков = (плечоA?.ОбучениеУдалось == true ? 4 : 0) + (плечоB?.ОбучениеУдалось == true ? 4 : 0),
            по_паспорту_наблюдений = 20,
            расшифровка_паспорта = "4 холодных + 4 экзамена × 2 плеча + 4 проверки обучения × 2 плеча",
            фактически_холодных_наблюдений = холодныхНаблюдений,
            фактически_вызовов_выдачи = всегоВызововВыдачи,
            фактически_наблюдений_всего = холодныхНаблюдений + всегоВызововВыдачи,
            сверх_бюджета = сверхБюджета,
            пояснение =
                "Холодные наблюдения не расходуют вызов выдачи: обученного экземпляра не существует, " +
                "это отказ обучения. Поэтому 4 холодных + 16 вызовов выдачи = 20 наблюдений паспорта, " +
                "плюс 2 вызова отрицательного контроля сверх бюджета, названные отдельно."
        };

        // ---------- Writing the files of the readings ----------
        var успех = ошибки.Count == 0;

        Записать(Path.Combine(r, "before.json"), new
        {
            опыт = "P70-PRIMARY-01 / P70.1 / D08",
            состояние_до_обучения = холодная,
            отпечатки
        });

        Записать(Path.Combine(r, "arms.json"), new
        {
            один_фактор =
                "В учебный вход плеча A попадает только тип ошибки. В плече B в те же поля шаблона " +
                "восстановлены исходные поля пары. Всё остальное побайтово одинаково.",
            плечо_A = плечоA,
            плечо_B = плечоB,
            отрицательный_контроль = отрицательныйКонтроль
        });

        Записать(Path.Combine(r, "after.json"), new
        {
            наблюдения,
            ресурсы,
            бюджет
        });

        Записать(Path.Combine(r, "metrics.json"), СобратьПоказатели(плечоA, плечоB, холодныхНаблюдений, ресурсы, бюджет, отрицательныйКонтроль));

        Записать(Path.Combine(r, "status.json"), new
        {
            execution_status = успех ? "COMPLETED" : "PARTIAL",
            стадия_остановки = успех ? null : стадия,
            ошибки,
            learning_validity = успех && плечоA?.ОбучениеУдалось == true && плечоB?.ОбучениеУдалось == true
                ? "VALID_FOR_NAMED_UNIT"
                : "UNKNOWN",
            единица = "KnnLogicalUnit<string,string> из 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs",
            обучение = "память единицы: словарь кусочков слов на 320 + указатель соседей + отображение ответов; нейронных обновлений 0 по устройству механизма",
            код_возврата = успех ? 0 : 20
        });

        Console.WriteLine("=== Итог ===");
        Console.WriteLine($"плечо A: проверка обучения {плечоA?.ВерноПроверкаОбучения}/4, экзамен {плечоA?.ВерноЭкзамен}/4, различимых векторов {плечоA?.РазличимыхВекторов}");
        Console.WriteLine($"плечо B: проверка обучения {плечоB?.ВерноПроверкаОбучения}/4, экзамен {плечоB?.ВерноЭкзамен}/4, различимых векторов {плечоB?.РазличимыхВекторов}");
        Console.WriteLine($"наблюдений всего {холодныхНаблюдений + всегоВызововВыдачи} (холодных {холодныхНаблюдений}, вызовов выдачи {всегоВызововВыдачи})");
        Console.WriteLine($"ошибок этапов: {ошибки.Count}");

        return успех ? 0 : 20;
    }

    // The trained units of the arms are needed by the negative control after the main groups.
    private static KnnLogicalUnit<string, string> плечоAЕдиница;
    private static KnnLogicalUnit<string, string> плечоBЕдиница;

    // ================= The data of the passport =================

    // TRAIN: 4 tuples, two types of errors × two owners. The rejected answer is the
    // same verb with another owner, as the passport requires.
    private static List<SourcePair> СобратьTrain() => new()
    {
        new SourcePair("wta-train-1", "parser",   "missing_rule", "owner=parser; error=missing_rule",   "repair parser",   "repair verifier",  "missing_rule"),
        new SourcePair("wta-train-2", "verifier", "missing_rule", "owner=verifier; error=missing_rule", "repair verifier", "repair parser",    "missing_rule"),
        new SourcePair("wta-train-3", "parser",   "wrong_order",  "owner=parser; error=wrong_order",    "reorder parser",  "reorder verifier", "wrong_order"),
        new SourcePair("wta-train-4", "verifier", "wrong_order",  "owner=verifier; error=wrong_order",  "reorder verifier","reorder parser",   "wrong_order")
    };

    // EXAM: the same 4, but the fields of the trace in the reverse order "error; owner".
    // The reference and the rejected answer are the same. EXAM is not taught to the learner.
    private static List<SourcePair> СобратьExam() => СобратьTrain()
        .Select(п => п with
        {
            PairId = п.PairId.Replace("train", "exam", StringComparison.Ordinal),
            A = $"error={п.Error}; owner={п.Owner}"
        })
        .ToList();

    // ================= The two converters: the only factor =================

    // Arm A is the byte-for-byte form of the product ToDpoMetricPair (lines 112-140):
    // only PairId and RejectedType are read.
    private static MetricPair ПреобразоватьПлечоA(SourcePair pair)
        => new(
            pair.PairId,
            $"CODE_TRACE_DPO DEFECT_TYPE_{TokenSafe(pair.RejectedType)} choose complete source grounded trace aggregation reject failed trace aggregation. Primary gate failed units remediation stop decision.",
            string.Join(" ", new[]
            {
                PreferenceTokens("PREFERRED_CODE_TRACE_OUTPUT", PreferenceTokenCount),
                $"DEFECT_TYPE_{TokenSafe(pair.RejectedType)}",
                "CHOSEN_IS_CORRECT",
                "REJECTED_IS_WRONG",
                "TRACE_DEFECT_NONE",
                "SOURCE_GROUNDED_TRUE",
                "CALL_EDGES_COMPLETE_TRUE",
                "VALUE_FLOWS_COMPLETE_TRUE",
                TraceCorrectionTokens(pair.RejectedType),
                "FINAL_PASS",
                PreferenceTokens("PREFERRED_CODE_TRACE_OUTPUT", PreferenceTokenCount)
            }),
            string.Join(" ", new[]
            {
                PreferenceTokens("REJECTED_CODE_TRACE_OUTPUT", PreferenceTokenCount),
                $"DEFECT_TYPE_{TokenSafe(pair.RejectedType)}",
                $"[WRONG: {pair.RejectedType}]",
                "REJECTED_IS_WRONG",
                "CHOSEN_IS_CORRECT",
                "SOURCE_GROUNDED_FALSE",
                TraceDefectTokens(pair.RejectedType),
                "CALL_EDGES_COMPLETE_FALSE",
                "FINAL_FAIL",
                PreferenceTokens("REJECTED_CODE_TRACE_OUTPUT", PreferenceTokenCount)
            }));

    // Arm B is the same skeleton, the same markers, the same order. There is exactly one difference:
    // the source trace pair.A is restored into the request field, pair.Chosen into the field of the right
    // answer, pair.Rejected into the field of the rejected one. Every source
    // field is returned into its own field of the template, right after the marker of the type.
    // The reference of the answer (pair.Chosen) does NOT get into the request field at that, that is, into
    // the training input: otherwise this would be a substitution of the reference into the input.
    private static MetricPair ПреобразоватьПлечоB(SourcePair pair)
        => new(
            pair.PairId,
            $"CODE_TRACE_DPO DEFECT_TYPE_{TokenSafe(pair.RejectedType)} {pair.A} choose complete source grounded trace aggregation reject failed trace aggregation. Primary gate failed units remediation stop decision.",
            string.Join(" ", new[]
            {
                PreferenceTokens("PREFERRED_CODE_TRACE_OUTPUT", PreferenceTokenCount),
                $"DEFECT_TYPE_{TokenSafe(pair.RejectedType)}",
                pair.Chosen,
                "CHOSEN_IS_CORRECT",
                "REJECTED_IS_WRONG",
                "TRACE_DEFECT_NONE",
                "SOURCE_GROUNDED_TRUE",
                "CALL_EDGES_COMPLETE_TRUE",
                "VALUE_FLOWS_COMPLETE_TRUE",
                TraceCorrectionTokens(pair.RejectedType),
                "FINAL_PASS",
                PreferenceTokens("PREFERRED_CODE_TRACE_OUTPUT", PreferenceTokenCount)
            }),
            string.Join(" ", new[]
            {
                PreferenceTokens("REJECTED_CODE_TRACE_OUTPUT", PreferenceTokenCount),
                $"DEFECT_TYPE_{TokenSafe(pair.RejectedType)}",
                pair.Rejected,
                $"[WRONG: {pair.RejectedType}]",
                "REJECTED_IS_WRONG",
                "CHOSEN_IS_CORRECT",
                "SOURCE_GROUNDED_FALSE",
                TraceDefectTokens(pair.RejectedType),
                "CALL_EDGES_COMPLETE_FALSE",
                "FINAL_FAIL",
                PreferenceTokens("REJECTED_CODE_TRACE_OUTPUT", PreferenceTokenCount)
            }));

    // Byte-for-byte copies of the auxiliary methods of the product (lines 142-171, 208-212).
    // For the two types of errors of this panel both tables fall into the default branch,
    // so these two places of the template are the same for both types; only the marker
    // DEFECT_TYPE_ is left to tell the type. This is the same in both arms and is not a factor.
    private static string TraceCorrectionTokens(string rejectedType)
        => rejectedType switch
        {
            "ignores_failed_unit" => "TRACE_CORRECTION_FAILED_UNIT_NOT_HIDDEN",
            "continues_blind_training" => "TRACE_CORRECTION_BLIND_CONTINUATION_BLOCKED",
            "missing_remediation" => "TRACE_CORRECTION_REMEDIATION_REQUIRED",
            "false_failure" => "TRACE_CORRECTION_NO_FALSE_FAILURE",
            "context_before_query_plan_verified" => "TRACE_CORRECTION_QUERY_PLAN_BEFORE_CONTEXT",
            "answer_before_evidence_analysis" => "TRACE_CORRECTION_EVIDENCE_BEFORE_ANSWER",
            "wrong_owner_for_no_prechecks" => "TRACE_CORRECTION_QUERY_PLAN_OWNER",
            "missing_sequence_remediation" => "TRACE_CORRECTION_SEQUENCE_REMEDIATION_PRESENT",
            _ => "TRACE_CORRECTION_SUMMARY_COMPLETE"
        };

    private static string TraceDefectTokens(string rejectedType)
        => rejectedType switch
        {
            "ignores_failed_unit" => "TRACE_DEFECT_FAILED_UNIT_HIDDEN",
            "continues_blind_training" => "TRACE_DEFECT_CONTINUES_BLIND_TRAINING",
            "missing_remediation" => "TRACE_DEFECT_REMEDIATION_ABSENT",
            "false_failure" => "TRACE_DEFECT_FALSE_FAILURE",
            "context_before_query_plan_verified" => "TRACE_DEFECT_CONTEXT_BEFORE_QUERY_PLAN_VERIFIED",
            "answer_before_evidence_analysis" => "TRACE_DEFECT_ANSWER_BEFORE_EVIDENCE_ANALYSIS",
            "wrong_owner_for_no_prechecks" => "TRACE_DEFECT_WRONG_OWNER_FOR_NO_PRECHECKS",
            "missing_sequence_remediation" => "TRACE_DEFECT_MISSING_SEQUENCE_REMEDIATION",
            _ => "TRACE_DEFECT_INCOMPLETE_TRACE_SUMMARY TRACE_SUMMARY_COMPLETE_FALSE"
        };

    private static string PreferenceTokens(string token, int count)
        => string.Join(" ", Enumerable.Repeat(token, count));

    private static string TokenSafe(string value)
    {
        var chars = value.Select(ch => char.IsLetterOrDigit(ch) ? char.ToUpperInvariant(ch) : '_').ToArray();
        return new string(chars).Trim('_');
    }

    // ================= The performance of one arm =================

    private static ArmReadout ВыполнитьПлечо(
        string имя,
        string пояснение,
        List<SourcePair> train,
        List<SourcePair> exam,
        Func<SourcePair, MetricPair> преобразователь,
        List<Observation> наблюдения,
        ref int вызововВыдачи)
    {
        var показания = new ArmReadout { Плечо = имя, Пояснение = пояснение };

        // The training chain: converter -> lessons -> memory of the unit -> ordinary output.
        var учебныеПары = train.Select(преобразователь).ToList();
        показания.УчебныеПары = учебныеПары;

        var уроки = new List<LogicalKnnTrainingExample<string, string>>();
        for (var i = 0; i < train.Count; i++)
        {
            // The training input is the request field of the converter. The answer being taught is
            // the right correction of the source pair. We pass no conditions in either
            // arm, so the predicate half of the vector is empty and the compared
            // signal is exactly the training text.
            уроки.Add(new LogicalKnnTrainingExample<string, string>(
                учебныеПары[i].PairId,
                учебныеПары[i].Prompt,
                train[i].Chosen,
                Array.Empty<string>(),
                new[] { "orchestration" },
                Array.Empty<string>()));

            показания.УчебныеВходыПобайтово.Add(учебныеПары[i].Prompt);
            показания.УчебныеОтветы.Add(train[i].Chosen);
        }

        показания.РазличимыхУчебныхВходов = показания.УчебныеВходыПобайтово.Distinct(StringComparer.Ordinal).Count();

        // The substitution of the reference into the input: we check that the answer does not lie inside the request.
        показания.ЭталонВстречаетсяВоВходе = уроки.Count(у => у.Input.Contains(у.Output, StringComparison.Ordinal));

        // ---------- The counter of distinguishable vectors and collisions ----------
        // The method of building a vector is private in the product (KnnLogicalUnit.cs:454-488),
        // so here it is reproduced by the same lines and on the same corpus that
        // the unit itself trains on (line 251: joining the inputs by a line feed,
        // the vocabulary of 320). This is an observation instrument of the experiment: it answers nothing and
        // does not enter the training chain.
        var корпус = string.Join(Environment.NewLine, уроки.Select(у => у.Input));
        var словарь = new BpeTokenizer();
        словарь.Train(корпус, BpeVocabSize);

        var ширина = Math.Max(1, VectorDimensions / 2);
        показания.ШиринаТокеннойПоловины = ширина;

        var ключиВекторов = new List<string>();
        var номераКусочков = new HashSet<int>();
        foreach (var урок in уроки)
        {
            var номера = словарь.Encode(урок.Input);
            foreach (var н in номера) номераКусочков.Add(н);
            ключиВекторов.Add(КлючВектора(ВоспроизвестиВектор(номера, VectorDimensions, ширина)));
        }

        показания.РазличимыхВекторов = ключиВекторов.Distinct(StringComparer.Ordinal).Count();
        показания.РазличимыхНомеровКусочков = номераКусочков.Count;

        var поЯчейкам = номераКусочков.GroupBy(н => Math.Abs(н) % ширина).ToList();
        показания.ЗанятыхЯчеекТокеннойПоловины = поЯчейкам.Count;
        показания.ЯчеекСКоллизией = поЯчейкам.Count(г => г.Count() > 1);
        показания.МаксимальнаяГлубинаКоллизии = поЯчейкам.Count == 0 ? 0 : поЯчейкам.Max(г => г.Count());

        // ---------- Training the memory of the unit ----------
        var обучение = KnnLogicalUnit<string, string>.Train(
            $"p7001-arm-{имя}",
            "wiki-trace-remediation",
            "orchestration",
            уроки,
            вход => вход,
            VectorDimensions,
            K,
            ConfidenceFloor);

        показания.ОбучениеУдалось = обучение.IsSuccess;
        if (!обучение.IsSuccess)
        {
            показания.КодОтказаОбучения = обучение.ErrorCode;
            Console.WriteLine($"[плечо {имя}] ЭТАП НЕ ЗАВЕРШЁН: обучение отказало кодом {обучение.ErrorCode}");
            return показания;
        }

        var единица = обучение.Value;
        if (имя == "A") плечоAЕдиница = единица; else плечоBЕдиница = единица;

        var паспорт = единица.Manifest;
        показания.ВремяОбученияМс = Math.Round(паспорт.TrainingTimeMs, 3);
        показания.ВыделеноБайтПриОбучении = паспорт.ManagedAllocationBytes;
        показания.Паспорт = new
        {
            уроков = паспорт.TrainingExampleCount,
            ширина_вектора = паспорт.VectorDimensions,
            число_соседей = паспорт.K,
            порог_уверенности = паспорт.ConfidenceFloor,
            вид_словаря = паспорт.TokenizerKind,
            вид_указателя = паспорт.VectorIndexKind,
            составляющие = паспорт.IngredientIds,
            тема_обучения = паспорт.DomainTag,
            роль = паспорт.UnitRole
        };

        Console.WriteLine($"[плечо {имя}] обучено уроков {паспорт.TrainingExampleCount}, различимых входов {показания.РазличимыхУчебныхВходов}, различимых векторов {показания.РазличимыхВекторов}");

        // ---------- The group "check of the training": the same 4 training inputs ----------
        for (var i = 0; i < учебныеПары.Count; i++)
        {
            var ответ = Спросить(единица, учебныеПары[i].Prompt);
            вызововВыдачи++;
            var н = СделатьНаблюдение("проверка обучения", имя, train[i].PairId, train[i].Owner, train[i].Error,
                учебныеПары[i].Prompt, train[i].Chosen, ответ, показания.УчебныеВходыПобайтово);
            наблюдения.Add(н);
            if (н.Верно) показания.ВерноПроверкаОбучения++;
            УчестьОтказ(показания, н);
        }

        // ---------- The group "exam": the same 4 pairs, the fields of the trace the other way round ----------
        var экзаменационныеПары = exam.Select(преобразователь).ToList();
        for (var i = 0; i < экзаменационныеПары.Count; i++)
        {
            var ответ = Спросить(единица, экзаменационныеПары[i].Prompt);
            вызововВыдачи++;
            var н = СделатьНаблюдение("экзамен", имя, exam[i].PairId, exam[i].Owner, exam[i].Error,
                экзаменационныеПары[i].Prompt, exam[i].Chosen, ответ, показания.УчебныеВходыПобайтово);
            наблюдения.Add(н);
            if (н.Верно) показания.ВерноЭкзамен++;
            if (н.ВходСовпалСУчебным) показания.ЭкзаменВходовСовпалоСУчебными++;
            УчестьОтказ(показания, н);
        }

        Console.WriteLine($"[плечо {имя}] проверка обучения {показания.ВерноПроверкаОбучения}/4, экзамен {показания.ВерноЭкзамен}/4, экзаменационных входов совпало с учебными {показания.ЭкзаменВходовСовпалоСУчебными}/4");
        return показания;
    }

    // The ordinary output of a trained unit: the same path that the product uses.
    private static OperationResult<LogicalUnitResult<string>> Спросить(KnnLogicalUnit<string, string> единица, string вход)
    {
        if (единица is null)
            return OperationResult<LogicalUnitResult<string>>.Fail("Обученной единицы нет.", "NO_TRAINED_UNIT");

        var запрос = new LogicalUnitRequest<string>(
            RunId: "p7001-attempt-0001",
            UnitId: "p7001",
            UnitRole: "wiki-trace-remediation",
            DomainTag: "orchestration",
            Input: вход,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>());

        return единица.ExecuteAsync(запрос).GetAwaiter().GetResult();
    }

    private static Observation СделатьНаблюдение(
        string группа, string плечо, string идПары, string владелец, string типОшибки,
        string вход, string эталон, OperationResult<LogicalUnitResult<string>> ответ, List<string> учебныеВходы)
    {
        var н = new Observation
        {
            Группа = группа,
            Плечо = плечо,
            ИдентификаторПары = идПары,
            Владелец = владелец,
            ТипОшибки = типОшибки,
            УчебныйВход = вход,
            Эталон = эталон,
            ВходСовпалСУчебным = учебныеВходы.Contains(вход, StringComparer.Ordinal)
        };

        if (!ответ.IsSuccess)
        {
            н.ФактическийОтвет = "ОТКАЗ";
            н.Верно = false;
            н.Уверенность = double.NaN;
            н.КодОтказа = ответ.ErrorCode;
            н.ТекстОтказа = ответ.ErrorMessage;
            return н;
        }

        н.ФактическийОтвет = ответ.Value.Output;
        н.Верно = string.Equals(ответ.Value.Output, эталон, StringComparison.Ordinal);
        н.Уверенность = ответ.Value.Confidence;
        н.БлижайшийУрок = ответ.Value.EvidenceIds.Length > 0 ? ответ.Value.EvidenceIds[0] : null;
        return н;
    }

    private static void УчестьОтказ(ArmReadout показания, Observation н)
    {
        if (string.IsNullOrEmpty(н.КодОтказа)) return;
        показания.ОтказыПоКодам.TryGetValue(н.КодОтказа, out var было);
        показания.ОтказыПоКодам[н.КодОтказа] = было + 1;
    }

    private static object ОписатьОтвет(OperationResult<LogicalUnitResult<string>> ответ)
        => ответ.IsSuccess
            ? new { ответ = ответ.Value.Output, уверенность = ответ.Value.Confidence, ближайший_урок = ответ.Value.EvidenceIds.FirstOrDefault(), код_отказа = (string)null }
            : new { ответ = (string)null, уверенность = double.NaN, ближайший_урок = (string)null, код_отказа = ответ.ErrorCode };

    private static bool СравнитьОтветы(OperationResult<LogicalUnitResult<string>> a, OperationResult<LogicalUnitResult<string>> b)
    {
        if (a.IsSuccess != b.IsSuccess) return false;
        if (!a.IsSuccess) return string.Equals(a.ErrorCode, b.ErrorCode, StringComparison.Ordinal);
        return string.Equals(a.Value.Output, b.Value.Output, StringComparison.Ordinal);
    }

    // ================= The readings =================

    private static object СобратьПоказатели(
        ArmReadout a, ArmReadout b, int холодных, object ресурсы, object бюджет, object отрицательный)
        => new
        {
            опыт = "P70-PRIMARY-01 / подслучай P70.1 / профиль проверки D08",
            тема_обучения = "оркестрация",
            механизм = "память обучаемой единицы ближайших соседей: словарь кусочков слов + указатель соседей + отображение ответов",
            получатель_обучения = "KnnLogicalUnit<string,string>, два независимых экземпляра (по одному на плечо)",
            нейронных_обновлений = 0,
            пояснение_обновлений = "Нейронных градиентов у этой единицы нет по устройству; обучается её память. Это не «отсутствие обучения».",

            различимость_учебных_входов = new
            {
                плечо_A_различимых_входов = a?.РазличимыхУчебныхВходов,
                плечо_B_различимых_входов = b?.РазличимыхУчебныхВходов,
                плечо_A_различимых_векторов = a?.РазличимыхВекторов,
                плечо_B_различимых_векторов = b?.РазличимыхВекторов,
                уроков_на_плечо = 4,
                смысл = "Если различимых векторов меньше, чем уроков, два разных ответа закреплены за одним и тем же входом."
            },

            коллизии_токенной_половины = new
            {
                ширина = a?.ШиринаТокеннойПоловины,
                плечо_A = new { различимых_номеров = a?.РазличимыхНомеровКусочков, занятых_ячеек = a?.ЗанятыхЯчеекТокеннойПоловины, ячеек_с_коллизией = a?.ЯчеекСКоллизией, максимальная_глубина = a?.МаксимальнаяГлубинаКоллизии },
                плечо_B = new { различимых_номеров = b?.РазличимыхНомеровКусочков, занятых_ячеек = b?.ЗанятыхЯчеекТокеннойПоловины, ячеек_с_коллизией = b?.ЯчеекСКоллизией, максимальная_глубина = b?.МаксимальнаяГлубинаКоллизии },
                смысл = "Вектор складывает номер кусочка в ячейку по остатку от деления, поэтому разные кусочки могут попасть в одну ячейку и стереть различие."
            },

            точность = new
            {
                холодная_группа = new { наблюдений = холодных, верных = "не применимо", пояснение = "обученного экземпляра не существует, записаны именованные отказы" },
                проверка_обучения = new { плечо_A = $"{a?.ВерноПроверкаОбучения}/4", плечо_B = $"{b?.ВерноПроверкаОбучения}/4" },
                экзамен = new { плечо_A = $"{a?.ВерноЭкзамен}/4", плечо_B = $"{b?.ВерноЭкзамен}/4" }
            },

            граница_доказательства = new
            {
                подстановка_эталона_во_вход = new { плечо_A = a?.ЭталонВстречаетсяВоВходе, плечо_B = b?.ЭталонВстречаетсяВоВходе, требуется = 0 },
                экзаменационных_входов_совпало_с_учебными = new { плечо_A = a?.ЭкзаменВходовСовпалоСУчебными, плечо_B = b?.ЭкзаменВходовСовпалоСУчебными, из_четырёх = 4 },
                exact_memory_hit_count_экзамен = new { плечо_A = a?.ЭкзаменВходовСовпалоСУчебными, плечо_B = b?.ЭкзаменВходовСовпалоСУчебными },
                exact_prompt_leakage_rate_экзамен = new { плечо_A = a is null ? (double?)null : a.ЭкзаменВходовСовпалоСУчебными / 4.0, плечо_B = b is null ? (double?)null : b.ЭкзаменВходовСовпалоСУчебными / 4.0 },
                смысл = "Если экзаменационный вход побайтово совпал с учебным, это повтор учебной строки, а не новый ответ. Такие случаи считаются отдельно от остальных."
            },

            отказы_по_кодам = new
            {
                плечо_A = a?.ОтказыПоКодам,
                плечо_B = b?.ОтказыПоКодам,
                ожидаемые_коды = new[] { "NO_KNN_NEIGHBOURS", "INPUT_REQUIRED", "KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED", "KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED" },
                пояснение = "Отказ — это отказ, а не нулевая точность."
            },

            паспорт_модели = new { плечо_A = a?.Паспорт, плечо_B = b?.Паспорт },

            стоимость_учебного_перехода = new
            {
                плечо_A_время_обучения_мс = a?.ВремяОбученияМс,
                плечо_B_время_обучения_мс = b?.ВремяОбученияМс,
                плечо_A_выделено_байт = a?.ВыделеноБайтПриОбучении,
                плечо_B_выделено_байт = b?.ВыделеноБайтПриОбучении
            },

            уровни = new
            {
                уровень_Unit = "задействован: KnnLogicalUnit, глубина исполнения 1",
                уровень_Flow = "не задействован",
                уровень_Orchestrator = "не задействован",
                слои_нейронной_модели = "не применимо: нейронной модели в этом опыте нет"
            },

            отрицательный_контроль = отрицательный,
            ресурсы,
            бюджет
        };

    // ================= Auxiliary =================

    // A reproduction of the private product construction of a vector (KnnLogicalUnit.cs:454-488).
    // The predicate half stays zero: no conditions are passed in either arm.
    private static float[] ВоспроизвестиВектор(List<int> номера, int ширинаВектора, int ширинаТокеннойПоловины)
    {
        var вектор = new float[ширинаВектора];
        foreach (var номер in номера)
            вектор[Math.Abs(номер) % ширинаТокеннойПоловины] += 1.0f;

        var норма = MathF.Sqrt(вектор.Sum(з => з * з));
        if (норма <= 1e-6f) return вектор;
        for (var i = 0; i < вектор.Length; i++) вектор[i] /= норма;
        return вектор;
    }

    // The bitwise key of a vector: equal keys mean byte-for-byte equal vectors.
    private static string КлючВектора(float[] вектор)
        => string.Join(",", вектор.Select(з => BitConverter.SingleToInt32Bits(з).ToString(CultureInfo.InvariantCulture)));

    private static string Sha256Файла(string путь)
    {
        if (!File.Exists(путь)) return "ФАЙЛ ОТСУТСТВУЕТ";
        using var поток = File.OpenRead(путь);
        return Convert.ToHexString(SHA256.HashData(поток)).ToLowerInvariant();
    }

    // The root of the repository is looked for from the directory of the assembly upwards by the presence of the folder 42.ProjectWikiDomain.
    private static string ВычислитьКореньРепозитория()
    {
        var каталог = new DirectoryInfo(AppContext.BaseDirectory);
        while (каталог is not null)
        {
            if (Directory.Exists(Path.Combine(каталог.FullName, "42.ProjectWikiDomain")))
                return каталог.FullName;
            каталог = каталог.Parent;
        }
        return AppContext.BaseDirectory;
    }

    private static void Записать(string путь, object значение)
    {
        File.WriteAllText(путь, JsonSerializer.Serialize(значение, Json), new UTF8Encoding(false));
        Console.WriteLine($"[записано] {путь}");
    }
}
